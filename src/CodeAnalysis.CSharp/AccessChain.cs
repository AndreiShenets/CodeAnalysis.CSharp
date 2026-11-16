using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp;

/// <summary>
/// A read-only model of one access chain: its receiver, its hops (<c>.</c>, <c>?.</c>, <c>!.</c> and <c>-&gt;</c>)
/// and the <c>(...)</c> / <c>[...]</c> / <c>?[...]</c> blocks attached to them, split into chain segments.
/// Hop owners (member access and conditional access) and hop blocks (argument lists) read the chain's shared
/// layout decision from it, so every owner reaches the same result from any position in the chain.
/// It never edits syntax.
/// </summary>
/// <remarks>
/// Build it from a chain root in its current enclosing context. The leading static path (namespace and type
/// names classified by <see cref="StaticPathClassification"/>) stands in for the receiver and its hops are not
/// counted. A chain with more than two counted hops expands; one with exactly two expands when a segment is
/// complex, a hop is separated, or its line is over width; one counted hop never expands.
/// </remarks>
/// <example>
/// <code><![CDATA[
/// items.FilterBy(value).OrderBy(value)                   // 2 counted hops, short simple segments: stays
/// items.FilterBy(value).OrderBy(value).ThenBy(value)     // 3 counted hops: expands
/// System.Linq.Enumerable.Range(first, second).ToList()   // static path System.Linq.Enumerable, 2 counted hops
/// items[first].FilterBy(value).OrderBy(value)[second]    // 2 counted hops with complex segments: expands
/// ]]></code></example>
internal sealed class AccessChain
{
    private const int SegmentLengthThreshold = 50;
    private const int ComplexityThreshold = 1;

    private readonly List<Segment> _segments;

    private AccessChain(ExpressionSyntax root, List<Segment> segments, int countedHopCount)
    {
        Root = root;
        _segments = segments;
        CountedHopCount = countedHopCount;
    }

    /// <summary>The number of hops after the static path.</summary>
    internal int CountedHopCount { get; }

    /// <summary>The chain's outermost expression.</summary>
    internal ExpressionSyntax Root { get; }

    /// <summary>
    /// Returns the outermost expression of the chain containing a node, following its actual parents.
    /// A node outside any chain is its own root.
    /// </summary>
    /// <example>For <c>items.FilterBy</c> in <c>Use(items.FilterBy(value).OrderBy(value))</c>, returns
    /// <c>items.FilterBy(value).OrderBy(value)</c>; the argument list of <c>Use</c> ends the chain.</example>
    internal static ExpressionSyntax GetRoot(ExpressionSyntax node)
    {
        ExpressionSyntax current = node;

        while (current.Parent is ExpressionSyntax parent && IsLink(parent, current))
        {
            current = parent;
        }

        return current;
    }

    /// <summary>
    /// Tests whether an expression is the outermost expression of a chain with at least one member access or
    /// <c>?.</c> hop.
    /// </summary>
    /// <example><c>items.Count</c> and <c>items?.Next</c>: true. <c>items.Count</c> inside
    /// <c>items.Count.ToString()</c>, <c>GetItems()</c> and <c>items[0]</c>: false.</example>
    internal static bool IsHopChainRoot(ExpressionSyntax expression)
    {
        if (expression.Parent is ExpressionSyntax parent && IsLink(parent, expression))
        {
            return false;
        }

        for (ExpressionSyntax? current = expression; current is not null;)
        {
            switch (current)
            {
                case MemberAccessExpressionSyntax:
                    return true;
                case ConditionalAccessExpressionSyntax access
                    when GetConditionalBinding(access) is MemberBindingExpressionSyntax:
                    return true;
                case ConditionalAccessExpressionSyntax access:
                    current = access.Expression;
                    break;
                case InvocationExpressionSyntax invocation:
                    current = invocation.Expression;
                    break;
                case ElementAccessExpressionSyntax access:
                    current = access.Expression;
                    break;
                case PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } postfix:
                    current = postfix.Operand;
                    break;
                default:
                    current = null;
                    break;
            }
        }

        return false;
    }

    /// <summary>Returns the member or element binding that starts a conditional access's bound part.</summary>
    /// <example>For <c>items?.Next.Value</c>, returns <c>.Next</c>; for <c>items?[0].Value</c>, <c>[0]</c>.</example>
    internal static ExpressionSyntax GetConditionalBinding(ConditionalAccessExpressionSyntax access)
    {
        ExpressionSyntax current = access.WhenNotNull;

        while (true)
        {
            switch (current)
            {
                case InvocationExpressionSyntax invocation:
                    current = invocation.Expression;
                    break;
                case ElementAccessExpressionSyntax element:
                    current = element.Expression;
                    break;
                case MemberAccessExpressionSyntax member:
                    current = member.Expression;
                    break;
                case PostfixUnaryExpressionSyntax postfix:
                    current = postfix.Operand;
                    break;
                case ConditionalAccessExpressionSyntax conditional:
                    current = conditional.Expression;
                    break;
                default:
                    return current;
            }
        }
    }

    /// <summary>
    /// Tests whether a child continues its parent's chain: the receiver side of an access, invocation, element
    /// access or <c>!</c>, or either side of a conditional access.
    /// </summary>
    /// <example><c>items</c> in <c>items.Count</c> and <c>items?.Count</c>: true. The argument in
    /// <c>Use(items)</c>: false.</example>
    internal static bool IsLink(ExpressionSyntax parent, SyntaxNode child) =>
        parent switch
        {
            MemberAccessExpressionSyntax access => access.Expression == child,
            InvocationExpressionSyntax invocation => invocation.Expression == child,
            ElementAccessExpressionSyntax access => access.Expression == child,
            PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } bang
                => bang.Operand == child,
            ConditionalAccessExpressionSyntax access => access.Expression == child || access.WhenNotNull == child,
            _ => false
        };

    /// <summary>Builds the chain model of a chain root.</summary>
    /// <example>For <c>items!.Next?[0].FilterBy(value)</c>: receiver segment <c>items</c>, then
    /// <c>!.Next?[0]</c> and <c>.FilterBy(value)</c>.</example>
    internal static AccessChain Create(ExpressionSyntax root)
    {
        List<Hop> hops = [];
        List<(SyntaxNode Block, bool IsCall, int HopCount)> blocks = [];

        Collect(root, null);

        int staticHopCount = 0;

        while (staticHopCount < hops.Count
            && hops[staticHopCount].Owner is MemberAccessExpressionSyntax access
            && access.IsStaticPath()
            && blocks.All(block => block.HopCount > staticHopCount + 1)
        )
        {
            staticHopCount++;
        }

        List<Segment> segments = [new Segment(null, root.GetFirstToken())];

        for (int index = staticHopCount; index < hops.Count; index++)
        {
            segments.Add(new Segment(hops[index], hops[index].LeadingToken));
        }

        for (int index = 0; index < segments.Count; index++)
        {
            segments[index].LastToken =
                index + 1 < segments.Count
                    ? segments[index + 1].FirstToken.GetPreviousToken()
                    : root.GetLastToken();
        }

        foreach ((SyntaxNode block, bool isCall, int hopCount) in blocks)
        {
            Segment segment = segments[System.Math.Max(0, hopCount - staticHopCount)];

            if (segment.Blocks.Count == 0)
            {
                segment.IsCall = isCall;
            }

            segment.Blocks.Add(block);
        }

        return new AccessChain(root, segments, hops.Count - staticHopCount);

        void Collect(ExpressionSyntax node, ConditionalAccessExpressionSyntax? conditional)
        {
            switch (node)
            {
                case InvocationExpressionSyntax invocation:
                    Collect(invocation.Expression, conditional);
                    blocks.Add((invocation.ArgumentList, !IsNameOf(invocation), hops.Count));
                    break;

                case ElementAccessExpressionSyntax access:
                    Collect(access.Expression, conditional);
                    blocks.Add((access.ArgumentList, false, hops.Count));
                    break;

                case MemberAccessExpressionSyntax access:
                    Collect(access.Expression, conditional);

                    hops.Add(
                        access.Expression is PostfixUnaryExpressionSyntax
                        {
                            RawKind: (int)SyntaxKind.SuppressNullableWarningExpression
                        } bang
                            ? new Hop(access, bang.OperatorToken, access.OperatorToken, access.Name, true)
                            : new Hop(access, access.OperatorToken, access.OperatorToken, access.Name, false)
                    );

                    break;

                case PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } postfix:
                    Collect(postfix.Operand, conditional);
                    break;

                case ConditionalAccessExpressionSyntax access:
                    Collect(access.Expression, conditional);
                    Collect(access.WhenNotNull, access);
                    break;

                case MemberBindingExpressionSyntax binding when conditional is not null:
                    hops.Add(new Hop(conditional, conditional.OperatorToken, binding.OperatorToken, binding.Name, true));
                    break;

                case ElementBindingExpressionSyntax binding:
                    blocks.Add((binding.ArgumentList, false, hops.Count));
                    break;
            }
        }
    }

    /// <summary>
    /// Returns the chain a block (an argument list or bracketed argument list) is attached to, or null when its
    /// host is not an invocation, element access or element binding.
    /// </summary>
    /// <example>For <c>(value)</c> in <c>Use(items.FilterBy(value))</c>, the chain <c>items.FilterBy(value)</c>;
    /// for <c>[0]</c> in <c>fixed int buffer[4]</c>, null.</example>
    internal static AccessChain? ForBlock(SyntaxNode block) =>
        block.Parent is InvocationExpressionSyntax
            or ElementAccessExpressionSyntax
            or ElementBindingExpressionSyntax
            ? Create(GetRoot((ExpressionSyntax)block.Parent))
            : null;

    /// <summary>
    /// Tests whether a block is a counted hop's list holding an argument that is itself a chain of at least two
    /// call segments, which makes the block chop so the inner chain does not run into the outer one.
    /// </summary>
    /// <example>True for <c>(other.FilterBy(value).OrderBy(value))</c> in
    /// <c>items.FilterBy(other.FilterBy(value).OrderBy(value))</c>; false for
    /// <c>(other.Settings.OrderBy(value))</c> and for <c>Use(other.FilterBy(value).OrderBy(value))</c>.</example>
    internal bool HasNestedCallChain(SyntaxNode block) =>
        IsHopBlock(block)
        && GetArguments(block).Any(argument => CountCallSegments(argument.Expression) >= 2);

    /// <summary>
    /// Counts the chain segments of an expression that invoke a method; <c>nameof(...)</c> is not a call.
    /// A non-chain expression has none.
    /// </summary>
    /// <example><c>other.FilterBy(value).OrderBy(value)</c>: 2. <c>other.Settings.OrderBy(value)</c>: 1.
    /// <c>nameof(value)</c>: 0.</example>
    internal static int CountCallSegments(ExpressionSyntax expression) =>
        expression is InvocationExpressionSyntax
            or MemberAccessExpressionSyntax
            or ConditionalAccessExpressionSyntax
            or ElementAccessExpressionSyntax
            ? Create(expression)._segments.Count(segment => segment.IsCall)
            : 0;

    /// <summary>
    /// Returns the hop owned by a member access or conditional access of this chain, or null when the node owns
    /// no counted hop, such as a static-path access.
    /// </summary>
    internal Hop? FindCountedHop(ExpressionSyntax owner)
    {
        for (int index = 1; index < _segments.Count; index++)
        {
            if (_segments[index].Hop!.Owner == owner)
            {
                return _segments[index].Hop;
            }
        }

        return null;
    }

    /// <summary>
    /// Tests whether a block (an argument list or bracketed argument list of this chain) is attached to a counted
    /// hop's segment rather than the receiver.
    /// </summary>
    /// <example>True for <c>(value)</c> in <c>items.FilterBy(value)</c>; false for <c>()</c> in
    /// <c>GetItems().FilterBy(value)</c>.</example>
    private bool IsHopBlock(SyntaxNode block) => GetSegmentIndex(block) > 0;

    /// <summary>
    /// Decides whether the chain takes its expanded layout: more than two counted hops; or exactly two in a
    /// multiline chain (an authored hop break included), with a complex segment, or on a line exceeding the
    /// maximum width. Read-only.
    /// </summary>
    /// <example>
    /// <code><![CDATA[
    /// items.FilterBy(value).OrderBy(value).ThenBy(value)  // true: three counted hops
    /// items.FilterBy(value)[first].OrderBy(value)         // true: .FilterBy(value)[first] is complex
    /// items.FilterBy(value).OrderBy(value)                // false at default width
    /// service.FilterBy(                                   // false: one counted hop
    ///     value
    /// );
    /// ]]></code></example>
    internal bool WillExpand(
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        CancellationToken cancellationToken
    )
    {
        if (CountedHopCount <= 1)
        {
            return false;
        }

        if (CountedHopCount > 2)
        {
            return true;
        }

        return Root.HasMultilineSpan(cancellationToken)
            || _segments.Any(segment => IsComplex(segment, options, indentationWalker, cancellationToken))
            || Root.GetFirstToken().IsMaxLineLengthExceeded(options, cancellationToken);
    }

    /// <summary>
    /// Decides whether a counted hop starts its own line. In an expanding chain every hop does, except that the
    /// first hop stays on the receiver line while the receiver and its own segment are simple, it was not authored
    /// on its own line, and that head line fits. Outside expansion, only an authored separated hop keeps its own
    /// line.
    /// </summary>
    /// <example>
    /// <code><![CDATA[
    /// items.FilterBy(value)       // first hop stays: the head is simple
    ///     .OrderBy(value)
    ///     .ThenBy(value);
    /// GetItems()[first]           // first hop moves: the receiver segment is complex
    ///     .FilterBy(value)
    ///     .OrderBy(value);
    /// ]]></code></example>
    internal bool WillBreakBefore(
        Hop hop,
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        CancellationToken cancellationToken
    )
    {
        if (IsSeparated(hop, cancellationToken))
        {
            return true;
        }

        if (!WillExpand(options, indentationWalker, cancellationToken))
        {
            return false;
        }

        return _segments[1].Hop != hop
            || IsComplex(_segments[0], options, indentationWalker, cancellationToken)
            || IsComplex(_segments[1], options, indentationWalker, cancellationToken)
            || Root.AncestorsAndSelf()
                .Last()
                .IsMaxLineLengthExceeded(options, Root.GetFirstToken(), _segments[1].LastToken, cancellationToken);
    }

    /// <summary>
    /// Predicts whether the line holding a block's opener will exceed the maximum width once this chain takes its
    /// layout, so a hop list measures its own hop line rather than the chain's current single line, including
    /// during analysis, which never applies the hop breaks. Returns null when the chain keeps its current lines,
    /// or when the opener is not on its segment's first physical line.
    /// </summary>
    /// <example>With max_line_length = 31, <c>(first)</c> in
    /// <c>source.Filter(first).Sort(first, second).Filter(first);</c> measures the head line
    /// <c>source.Filter(first)</c>: false. <c>(first, second)</c> measures its hop line
    /// <c>.Sort(first, second)</c> at the hop level: true.</example>
    internal bool? IsBlockLineExceeded(
        SyntaxNode block,
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        CancellationToken cancellationToken
    )
    {
        int index = GetSegmentIndex(block);

        if (index < 0 || !WillExpand(options, indentationWalker, cancellationToken))
        {
            return null;
        }

        int start = index;

        while (start > 0 && !WillBreakBefore(_segments[start].Hop!, options, indentationWalker, cancellationToken))
        {
            start--;
        }

        int end = index + 1;

        while (end < _segments.Count
            && !WillBreakBefore(_segments[end].Hop!, options, indentationWalker, cancellationToken)
        )
        {
            end++;
        }

        SyntaxToken first = _segments[start].FirstToken;
        SyntaxToken last = end < _segments.Count ? _segments[end].FirstToken.GetPreviousToken() : default;

        if (TextSpan.FromBounds(first.SpanStart, block.SpanStart).IsMultiline(Root.SyntaxTree, cancellationToken))
        {
            return null;
        }

        if (start == 0)
        {
            return last.RawKind == 0
                ? first.IsMaxLineLengthExceeded(options, cancellationToken)
                : Root.AncestorsAndSelf().Last().IsMaxLineLengthExceeded(options, first, last, cancellationToken);
        }

        long indentWidth = (long)(indentationWalker.GetIndentCount(Root) + 1) * options.IndentSize;

        return indentWidth > options.MaxLineLength
            || first.IsLineLengthExceeded(
                last,
                (uint)(options.MaxLineLength - indentWidth),
                options.IndentSize,
                cancellationToken
            );
    }

    /// <summary>
    /// Tests whether a hop keeps its own line: it is authored there, or only whitespace separates its <c>?</c> or
    /// <c>!</c> from the dot, which moves the prefix down to lead the hop line.
    /// </summary>
    /// <example><c>items</c> / <c>.FilterBy(value)</c> and <c>items?</c> / <c>.FilterBy(value)</c>: true.
    /// <c>items? // keep</c> / <c>.FilterBy(value)</c> and <c>items.</c> / <c>FilterBy(value)</c>: false.</example>
    private bool IsSeparated(Hop? hop, CancellationToken cancellationToken)
    {
        if (hop is null)
        {
            return false;
        }

        SyntaxTree syntaxTree = Root.SyntaxTree;
        SyntaxToken previous = hop.LeadingToken.GetPreviousToken();

        if (previous.RawKind == 0
            || !previous.Span.ConnectsOnTheSameLineWith(hop.LeadingToken.Span, syntaxTree, cancellationToken)
        )
        {
            return true;
        }

        return hop.Prefixed
            && !hop.LeadingToken.Span.ConnectsOnTheSameLineWith(hop.DotToken.Span, syntaxTree, cancellationToken)
            && hop.LeadingToken.TrailingTrivia.Concat(hop.DotToken.LeadingTrivia)
                .All(static trivia => trivia.Kind() is SyntaxKind.WhitespaceTrivia or SyntaxKind.EndOfLineTrivia);
    }

    /// <summary>
    /// Tests whether a segment is complex: its own text is longer than fifty characters, it is or will be
    /// multiline, or its complexity exceeds one. Complexity counts attached blocks, a leading <c>?.</c> or
    /// <c>!.</c>, and blocks with an argument chain of at least two call segments, only as far as needed.
    /// </summary>
    private bool IsComplex(
        Segment segment,
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        CancellationToken cancellationToken
    )
    {
        TextSpan span = TextSpan.FromBounds(segment.FirstToken.SpanStart, segment.LastToken.Span.End);

        if (span.Length > SegmentLengthThreshold || span.IsMultiline(Root.SyntaxTree, cancellationToken))
        {
            return true;
        }

        int complexity = segment.Hop?.Prefixed == true ? 1 : 0;

        foreach (SyntaxNode block in segment.Blocks)
        {
            SeparatedSyntaxList<ArgumentSyntax> arguments = GetArguments(block);

            if (arguments.Any(argument => argument.WillBeMultiline(options, indentationWalker, cancellationToken)))
            {
                return true;
            }

            complexity++;

            if (complexity > ComplexityThreshold)
            {
                return true;
            }

            if (arguments.Any(argument => CountCallSegments(argument.Expression) >= 2))
            {
                complexity++;

                if (complexity > ComplexityThreshold)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private int GetSegmentIndex(SyntaxNode block)
    {
        for (int index = 0; index < _segments.Count; index++)
        {
            foreach (SyntaxNode candidate in _segments[index].Blocks)
            {
                if (candidate == block)
                {
                    return index;
                }
            }
        }

        return -1;
    }

    private static SeparatedSyntaxList<ArgumentSyntax> GetArguments(SyntaxNode block) =>
        block switch
        {
            ArgumentListSyntax list => list.Arguments,
            BracketedArgumentListSyntax list => list.Arguments,
            _ => default
        };

    private static bool IsNameOf(InvocationExpressionSyntax invocation) =>
        invocation.Expression is IdentifierNameSyntax { Identifier.ValueText: "nameof" };

    /// <summary>
    /// One hop: its owner (a member access, or the conditional access whose <c>?</c> leads it), the token that
    /// leads the hop line (<c>.</c>, <c>-&gt;</c>, <c>!</c> or <c>?</c>), its dot and name, and whether a
    /// <c>?</c> or <c>!</c> prefixes the dot.
    /// </summary>
    internal sealed class Hop(
        ExpressionSyntax owner,
        SyntaxToken leadingToken,
        SyntaxToken dotToken,
        SimpleNameSyntax name,
        bool prefixed
    )
    {
        internal ExpressionSyntax Owner { get; } = owner;
        internal SyntaxToken LeadingToken { get; } = leadingToken;
        internal SyntaxToken DotToken { get; } = dotToken;
        internal SimpleNameSyntax Name { get; } = name;
        internal bool Prefixed { get; } = prefixed;
    }

    private sealed class Segment(Hop? hop, SyntaxToken firstToken)
    {
        internal Hop? Hop { get; } = hop;
        internal SyntaxToken FirstToken { get; } = firstToken;
        internal SyntaxToken LastToken { get; set; }
        internal List<SyntaxNode> Blocks { get; } = [];
        internal bool IsCall { get; set; }
    }
}

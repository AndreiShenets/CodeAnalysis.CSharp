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
/// complex, a hop is separated, or its line is over width; one counted hop expands only when its receiver is a
/// call that is or will be multiline.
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
    private const uint SegmentLengthThreshold = 50;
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

    /// <summary>The number of segments that invoke a method; <c>nameof(...)</c> is not a call.</summary>
    internal int CallSegmentCount => _segments.Count(segment => segment.IsCall);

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
    /// Tests whether a block is a counted hop's list holding an argument that is itself a chain of at least two
    /// call segments, which makes the block chop so the inner chain does not run into the outer one.
    /// </summary>
    /// <example>True for <c>(other.FilterBy(value).OrderBy(value))</c> in
    /// <c>items.FilterBy(other.FilterBy(value).OrderBy(value))</c>; false for
    /// <c>(other.Settings.OrderBy(value))</c> and for <c>Use(other.FilterBy(value).OrderBy(value))</c>.</example>
    internal bool HasNestedCallChain(SyntaxNode block) =>
        IsHopBlock(block)
        && GetArguments(block).Any(argument => argument.Expression.CountCallSegments() >= 2);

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
    /// Decides whether the chain takes its expanded layout: more than two counted hops; exactly two in a chain
    /// with a separated hop, a complex segment, or an overlong line; or one counted hop after a receiver invocation,
    /// <c>nameof</c> and a delegate invoked after an index included, that is or will be multiline. Breaks inside blocks that their entries will join do not count. Read-only.
    /// </summary>
    /// <example>
    /// <code><![CDATA[
    /// items.FilterBy(value).OrderBy(value).ThenBy(value)  // true: three counted hops
    /// items.FilterBy(value)[first].OrderBy(value)         // true: .FilterBy(value)[first] is complex
    /// items.FilterBy(value).OrderBy(value)                // false at default width
    /// service.FilterBy(                                   // false: one counted hop
    ///     value
    /// );
    /// nameof(                                             // true: one hop after a multiline receiver invocation
    ///     value
    /// ).Length
    /// ]]></code></example>
    internal bool WillExpand(
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        CancellationToken cancellationToken
    )
    {
        if (CountedHopCount == 0)
        {
            return false;
        }

        if (CountedHopCount == 1)
        {
            // Any invocation counts here, nameof included: a multiline receiver invocation always expands one hop.
            return _segments[0].Blocks.Any(block => block is ArgumentListSyntax)
                && IsSegmentMultiline(_segments[0], options, indentationWalker, cancellationToken);
        }

        if (CountedHopCount > 2)
        {
            return true;
        }

        if (_segments.Skip(1).Any(segment => IsSeparated(segment.Hop, cancellationToken))
            || _segments.Any(segment => IsComplex(segment, options, indentationWalker, cancellationToken))
        )
        {
            return true;
        }

        // A two-hop chain that spans lines without separated hops or multiline segments has only breaks its blocks'
        // entries will join, so its line measures as joined.
        return Root.HasMultilineSpan(cancellationToken)
            ? Root.GetFirstToken().IsJoinedMaxLineLengthExceeded(Root.GetLastToken(), options, cancellationToken)
            : Root.GetFirstToken().IsMaxLineLengthExceeded(options, cancellationToken);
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
    /// Predicts that the single counted hop breaks only because its receiver invocation will chop for width on the
    /// head line it shares with that hop: the hop is not yet broken and a receiver argument list will be multiline.
    /// </summary>
    /// <example>At max_line_length = 20 and level 2, <c>M(a, b)?.M(a, b);</c> is 26 columns, so <c>(a, b)</c> of
    /// <c>M</c> chops and the hop then expands: true. <c>items?.Next</c>: false, since its receiver has no
    /// invocation.</example>
    internal bool WillReceiverChopForWidth(
        Hop hop,
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        CancellationToken cancellationToken
    ) =>
        CountedHopCount == 1
            && _segments[1].Hop == hop
            && !WillBreakBefore(hop, options, indentationWalker, cancellationToken)
            && _segments[0].Blocks.Any(
                block => block is ArgumentListSyntax
                    && block.WillBeMultiline(options, indentationWalker, cancellationToken)
            );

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
            || first.IsSyntaxWidthExceeded(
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
        if (IsSegmentMultiline(segment, options, indentationWalker, cancellationToken))
        {
            return true;
        }

        TextSpan span = TextSpan.FromBounds(segment.FirstToken.SpanStart, segment.LastToken.Span.End);

        bool lengthExceeded =
            span.IsMultiline(Root.SyntaxTree, cancellationToken)
                ? segment.FirstToken.IsJoinedSyntaxWidthExceeded(
                    segment.LastToken,
                    SegmentLengthThreshold,
                    options.IndentSize,
                    cancellationToken
                )
                : segment.FirstToken.IsSyntaxWidthExceeded(
                    segment.LastToken,
                    SegmentLengthThreshold,
                    options.IndentSize,
                    cancellationToken
                );

        if (lengthExceeded)
        {
            return true;
        }

        int complexity = segment.Hop?.Prefixed == true ? 1 : 0;

        foreach (SyntaxNode block in segment.Blocks)
        {
            SeparatedSyntaxList<ArgumentSyntax> arguments = GetArguments(block);

            complexity++;

            if (complexity > ComplexityThreshold)
            {
                return true;
            }

            if (arguments.Any(argument => argument.Expression.CountCallSegments() >= 2))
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

    private bool IsSegmentMultiline(
        Segment segment,
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        CancellationToken cancellationToken
    )
    {
        SyntaxToken first = segment.FirstToken;

        foreach (SyntaxNode block in segment.Blocks)
        {
            if (HasStayingBreak(first, block.GetFirstToken(), options, indentationWalker, cancellationToken)
                || IsBlockMultiline(block, options, indentationWalker, cancellationToken)
            )
            {
                return true;
            }

            first = block.GetLastToken();
        }

        return HasStayingBreak(first, segment.LastToken, options, indentationWalker, cancellationToken);
    }

    /// <summary>
    /// Tests whether a break between two adjacent tokens from <paramref name="first"/> through
    /// <paramref name="last"/> stays: the chain owns it, or the smallest node holding both tokens will be
    /// multiline after its own formatting. A break that a hop name's owner joins, such as <c>Get</c> / <c>&lt;int&gt;</c>,
    /// does not count. Read-only; reads the original chain.
    /// </summary>
    /// <example>
    /// <code>
    /// items.Get
    ///     &lt;int&gt;()       // false: the generic name joins its type argument list
    /// items
    ///     .Get&lt;int&gt;()    // true: the chain owns the hop break
    /// </code></example>
    private bool HasStayingBreak(
        SyntaxToken first,
        SyntaxToken last,
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        CancellationToken cancellationToken
    )
    {
        SyntaxToken token = first;

        while (token.SpanStart < last.SpanStart)
        {
            cancellationToken.ThrowIfCancellationRequested();

            SyntaxToken next = token.GetNextToken();

            if (!token.Span.ConnectsOnTheSameLineWith(next.Span, Root.SyntaxTree, cancellationToken))
            {
                SyntaxNode owner = token.Parent!.AncestorsAndSelf().First(node => node.Span.Contains(next.Span));

                if (owner is MemberAccessExpressionSyntax
                        or ConditionalAccessExpressionSyntax
                        or MemberBindingExpressionSyntax
                        or InvocationExpressionSyntax
                        or ElementAccessExpressionSyntax
                        or PostfixUnaryExpressionSyntax
                    || owner.WillBeMultiline(options, indentationWalker, cancellationToken)
                )
                {
                    return true;
                }
            }

            token = next;
        }

        return false;
    }

    private bool IsBlockMultiline(
        SyntaxNode block,
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        CancellationToken cancellationToken
    ) =>
        block switch
        {
            ArgumentListSyntax list =>
                list.IsAuthoredMultiline(
                    list.OpenParenToken,
                    list.Arguments.GetWithSeparators(),
                    list.CloseParenToken,
                    options,
                    indentationWalker,
                    cancellationToken
                ),
            BracketedArgumentListSyntax list =>
                list.IsAuthoredMultiline(
                    list.OpenBracketToken,
                    list.Arguments.GetWithSeparators(),
                    list.CloseBracketToken,
                    options,
                    indentationWalker,
                    cancellationToken
                ),
            _ => block.HasMultilineSpan(cancellationToken)
        };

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

    /// <summary>
    /// Tests syntactically whether an invocation is the <c>nameof</c> operator: the bare <c>nameof</c> name with
    /// exactly one argument, the only form the operator takes. A call with other arity, or through the escaped
    /// <c>@nameof</c>, is a method named <c>nameof</c>.
    /// </summary>
    /// <example><c>nameof(value)</c> returns true; <c>nameof(1, 2)</c> returns false.</example>
    private static bool IsNameOf(InvocationExpressionSyntax invocation) =>
        invocation.Expression is IdentifierNameSyntax { Identifier.Text: "nameof" }
        && invocation.ArgumentList.Arguments.Count == 1;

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

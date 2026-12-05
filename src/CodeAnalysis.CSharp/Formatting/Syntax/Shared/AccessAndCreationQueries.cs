using System;
using System.Collections.Generic;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;

/// <summary>Connected-layout queries and owned boundary operations shared by access and creation formatters.</summary>
internal static class AccessAndCreationQueries
{
    internal static void JoinCommas<TNode>(FormatContext context, SeparatedSyntaxList<TNode> entries)
        where TNode : SyntaxNode
    {
        for (int index = 0; index < entries.SeparatorCount; index++)
        {
            _ = context.JoinWhitespaceOnly(entries[index], entries.GetSeparator(index), InlineSeparator.None);
        }
    }

    internal static bool CanJoinLoneEquals(FormatContext context, EqualsValueClauseSyntax clause) =>
        !context.OnSameLine(clause.EqualsToken, clause.Value) && context.CanJoin(clause.EqualsToken);

    internal static bool CanJoinLoneEquals(FormatContext context, SyntaxToken equalsToken) =>
        context.GetTrailingTrivia(equalsToken).Any(static trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia))
        && context.CanJoin(equalsToken);

    internal static void ReformatHopName(FormatContext context, SyntaxToken op, SimpleNameSyntax name, uint indent)
    {
        if (!context.JoinWhitespaceOnly(op, name, InlineSeparator.None))
        {
            _ = context.ReformatBoundary(op, name, BoundaryLayout.Structural(indent, breakRequired: false));
        }
    }

    /// <summary>Moves the whitespace-only break between a hop prefix and its dot before the prefix.</summary>
    internal static void MoveHopBreak(FormatContext context, SyntaxToken prefix, SyntaxToken following)
    {
        int prefixIndex = context.Gaps.IndexOf(prefix);

        if (context.Gaps.IsFrozenGap(prefixIndex) || !context.CanJoin(following))
        {
            return;
        }

        // A prefix already leading its line has the break before it; only the break after it is joined.
        bool prefixLeads = context.IsLineLeading(prefix);

        SyntaxTriviaList trailing =
            context.Gaps.GetGapTrailing(prefixIndex)
                .AddRange(context.GetTrailingTrivia(prefix))
                .AddRange(context.GetLeadingTrivia(following));

        if (context.JoinWhitespaceOnly(prefix, following, InlineSeparator.None) && !prefixLeads)
        {
            _ = context.Gaps.WriteGap(prefixIndex, trailing, context.GetLeadingTrivia(prefix));
        }
    }

    internal static bool WillChopArguments(
        FormatContext context,
        BaseArgumentListSyntax node,
        SyntaxToken opener,
        SyntaxToken closer,
        bool includeWidth
    )
    {
        if (node.Arguments.Any(argument => context.WillBeMultiline(argument, includeWidth)))
        {
            return true;
        }

        if (node.Parent is InvocationExpressionSyntax or ElementAccessExpressionSyntax or ElementBindingExpressionSyntax)
        {
            ExpressionSyntax root = ((ExpressionSyntax)node.Parent).GetAccessChainRoot();
            ConnectedAccessChain chain = new(root, context);

            if (chain.HasNestedCallChain(node))
            {
                return true;
            }

            if (includeWidth && chain.IsBlockLineExceeded(node) is { } segmentExceeded)
            {
                return segmentExceeded;
            }
        }

        return includeWidth
            && (
                context.IsMaxLineLengthExceeded(opener)
                || (
                    node is ArgumentListSyntax
                    && context.IsMultiline(node)
                    && context.IsJoinedMaxLineLengthExceeded(opener, closer)
                )
            );
    }

    /// <summary>Predicts multiline layout without using the call stack to walk the receiver and binding spine.</summary>
    internal static bool WillAccessBeMultiline(FormatContext context, ExpressionSyntax node, bool includeWidth)
    {
        Stack<SyntaxNode> pending = new();
        ConnectedAccessChain? chain = null;

        pending.Push(node);

        while (pending.Count > 0)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            SyntaxNode part = pending.Pop();

            switch (part)
            {
                case InvocationExpressionSyntax invocation:
                    if (context.StaysSeparated(invocation.Expression, invocation.ArgumentList))
                    {
                        return true;
                    }

                    pending.Push(invocation.ArgumentList);
                    pending.Push(invocation.Expression);
                    break;

                case ElementAccessExpressionSyntax element:
                    if (context.StaysSeparated(element.Expression, element.ArgumentList))
                    {
                        return true;
                    }

                    pending.Push(element.ArgumentList);
                    pending.Push(element.Expression);
                    break;

                case MemberAccessExpressionSyntax member:
                    if (!context.OnSameLine(member.Expression, member.OperatorToken)
                        || context.StaysSeparated(member.OperatorToken, member.Name)
                        || context.WillBeMultiline(member.Name, includeWidth)
                        || HopBreaks(member)
                    )
                    {
                        return true;
                    }

                    pending.Push(member.Expression);
                    break;

                case ConditionalAccessExpressionSyntax conditional:
                    bool memberBinding = conditional.GetConditionalBinding() is MemberBindingExpressionSyntax;

                    if (memberBinding
                        ? context.HasBreakBetweenDirectParts(conditional) || HopBreaks(conditional)
                        : context.StaysSeparated(conditional.Expression, conditional.OperatorToken)
                            || context.StaysSeparated(conditional.OperatorToken, conditional.WhenNotNull))
                    {
                        return true;
                    }

                    pending.Push(conditional.WhenNotNull);
                    pending.Push(conditional.Expression);
                    break;

                case PostfixUnaryExpressionSyntax bang when bang.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                    if (bang.Parent is MemberAccessExpressionSyntax bangAccess && bangAccess.Expression == bang
                        ? context.IsMultiline(bang)
                        : context.StaysSeparated(bang.Operand, bang.OperatorToken))
                    {
                        return true;
                    }

                    pending.Push(bang.Operand);
                    break;

                default:
                    if (context.WillBeMultiline(part, includeWidth))
                    {
                        return true;
                    }

                    break;
            }
        }

        return false;

        bool HopBreaks(ExpressionSyntax hopOwner)
        {
            chain ??= new ConnectedAccessChain(node.GetAccessChainRoot(), context);
            int hop = chain.FindCountedHop(hopOwner);

            return hop > 0 && chain.WillBreakBefore(hop, includeWidth);
        }
    }
}

/// <summary>The portion of an access chain that each hop and attached argument list measures together.</summary>
internal sealed class ConnectedAccessChain
{
    private const uint SegmentLengthThreshold = 50;
    private readonly FormatContext _context;
    private readonly ExpressionSyntax _root;
    private readonly List<Segment> _segments;

    internal ConnectedAccessChain(ExpressionSyntax root, FormatContext context)
    {
        _root = root;
        _context = context;

        List<AccessChainHop> hops = [];
        List<(BaseArgumentListSyntax List, bool IsCall, int HopCount)> blocks = [];
        Stack<(ExpressionSyntax? Node, ConditionalAccessExpressionSyntax? Conditional, BaseArgumentListSyntax? Block, AccessChainHop? Hop)> pending = new();

        pending.Push((root, null, null, null));

        while (pending.Count > 0)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            (ExpressionSyntax? Node, ConditionalAccessExpressionSyntax? Conditional, BaseArgumentListSyntax? Block, AccessChainHop? Hop) part =
                pending.Pop();

            if (part.Hop is { } hop)
            {
                hops.Add(hop);
                continue;
            }

            if (part.Block is { } block)
            {
                blocks.Add((block, block.Parent is InvocationExpressionSyntax, hops.Count));
                continue;
            }

            switch (part.Node)
            {
                case InvocationExpressionSyntax invocation:
                    pending.Push((null, null, invocation.ArgumentList, null));
                    pending.Push((invocation.Expression, part.Conditional, null, null));
                    break;

                case ElementAccessExpressionSyntax element:
                    pending.Push((null, null, element.ArgumentList, null));
                    pending.Push((element.Expression, part.Conditional, null, null));
                    break;

                case MemberAccessExpressionSyntax member:
                    bool prefixed =
                        member.Expression is PostfixUnaryExpressionSyntax bang
                        && bang.IsKind(SyntaxKind.SuppressNullableWarningExpression);

                    SyntaxToken leading =
                        prefixed ? ((PostfixUnaryExpressionSyntax)member.Expression).OperatorToken : member.OperatorToken;

                    pending.Push((null, null, null, new AccessChainHop(member, leading, member.OperatorToken, member.Name, prefixed)));
                    pending.Push((member.Expression, part.Conditional, null, null));
                    break;

                case PostfixUnaryExpressionSyntax postfix when postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                    pending.Push((postfix.Operand, part.Conditional, null, null));
                    break;

                case ConditionalAccessExpressionSyntax conditional:
                    pending.Push((conditional.WhenNotNull, conditional, null, null));
                    pending.Push((conditional.Expression, part.Conditional, null, null));
                    break;

                case MemberBindingExpressionSyntax binding when part.Conditional is { } conditional:
                    hops.Add(new AccessChainHop(conditional, conditional.OperatorToken, binding.OperatorToken, binding.Name, true));
                    break;

                case ElementBindingExpressionSyntax binding:
                    blocks.Add((binding.ArgumentList, false, hops.Count));
                    break;
            }
        }

        int staticHopCount = 0;
        int firstBlockHopCount = blocks.Count == 0 ? int.MaxValue : blocks[0].HopCount;

        while (staticHopCount < hops.Count
            && staticHopCount + 1 < firstBlockHopCount
            && hops[staticHopCount].Owner is MemberAccessExpressionSyntax access
            && context.IsStaticPath(access)
        )
        {
            staticHopCount++;
        }

        _segments = [new Segment(null, root.GetFirstToken())];

        for (int index = staticHopCount; index < hops.Count; index++)
        {
            _segments.Add(new Segment(hops[index], hops[index].LeadingToken));
        }

        for (int index = 0; index < _segments.Count; index++)
        {
            _segments[index].LastToken =
                index + 1 < _segments.Count
                    ? context.PreviousToken(_segments[index + 1].FirstToken)
                    : root.GetLastToken();
        }

        foreach ((BaseArgumentListSyntax block, bool isCall, int hopCount) in blocks)
        {
            Segment segment = _segments[Math.Max(0, hopCount - staticHopCount)];

            if (segment.Blocks.Count == 0)
            {
                segment.IsCall = isCall;
            }

            segment.Blocks.Add(block);
        }
    }

    internal int FindCountedHop(ExpressionSyntax owner)
    {
        for (int index = 1; index < _segments.Count; index++)
        {
            if (_segments[index].Hop!.Owner == owner)
            {
                return index;
            }
        }

        return -1;
    }

    internal bool HasNestedCallChain(SyntaxNode block) =>
        FindBlock(block) > 0 && ((BaseArgumentListSyntax)block).Arguments.Any(HasNestedCallChain);

    internal bool WillBreakBefore(int index, bool includeWidth)
    {
        if (IsSeparated(_segments[index].Hop!))
        {
            return true;
        }

        return WillExpand(includeWidth)
            && (
                index != 1
                || IsComplex(_segments[0], includeWidth)
                || IsComplex(_segments[1], includeWidth)
                || (
                    includeWidth
                    && _context.IsMaxLineLengthExceeded(_root.GetFirstToken(), _context.Gaps.Root, _segments[1].LastToken)
                )
            );
    }

    internal bool WillReceiverChopForWidth(int index) =>
        _segments.Count == 2
        && index == 1
        && !WillBreakBefore(index, includeWidth: true)
        && _segments[0].Blocks.Any(block => block is ArgumentListSyntax && _context.WillBeMultiline(block));

    internal bool? IsBlockLineExceeded(BaseArgumentListSyntax block)
    {
        int index = FindBlock(block);

        if (index < 0 || !WillExpand(includeWidth: true))
        {
            return null;
        }

        int start = index;

        while (start > 0 && !WillBreakBefore(start, includeWidth: true))
        {
            start--;
        }

        int end = index + 1;

        while (end < _segments.Count && !WillBreakBefore(end, includeWidth: true))
        {
            end++;
        }

        SyntaxToken first = _segments[start].FirstToken;
        SyntaxToken last = end == _segments.Count ? default : _context.PreviousToken(_segments[end].FirstToken);

        if (!_context.OnSameLine(first, block.GetFirstToken()))
        {
            return null;
        }

        if (start == 0)
        {
            return last.RawKind == 0
                ? _context.IsMaxLineLengthExceeded(first)
                : _context.IsMaxLineLengthExceeded(first, _context.Gaps.Root, last);
        }

        long indent = (long)(_context.GetBaseline(_root) + 1) * _context.Options.IndentSize;
        uint maximum = _context.Options.MaxLineLength;

        return indent > maximum || _context.IsSyntaxWidthExceeded(first, last, (uint)(maximum - indent));
    }

    private bool WillExpand(bool includeWidth)
    {
        switch (_segments.Count)
        {
            case 1:
                return false;

            case 2:
                return _segments[0].Blocks.Any(static block => block is ArgumentListSyntax)
                    && IsSegmentMultiline(_segments[0], includeWidth);

            case > 3:
                return true;
        }

        if (IsSeparated(_segments[1].Hop!)
            || IsSeparated(_segments[2].Hop!)
            || _segments.Any(segment => IsComplex(segment, includeWidth))
        )
        {
            return true;
        }

        if (!includeWidth)
        {
            return false;
        }

        SyntaxToken first = _root.GetFirstToken();

        return _context.IsMultiline(_root)
            ? _context.IsJoinedMaxLineLengthExceeded(first, _root.GetLastToken())
            : _context.IsMaxLineLengthExceeded(first);
    }

    private bool IsSeparated(AccessChainHop hop) =>
        _context.IsLineLeading(hop.LeadingToken) || (hop.Prefixed && _context.CanJoin(hop.DotToken));

    private bool IsComplex(Segment segment, bool includeWidth)
    {
        if (IsSegmentMultiline(segment, includeWidth))
        {
            return true;
        }

        bool lengthExceeded =
            _context.SpansLines(segment.FirstToken, segment.LastToken)
                ? _context.IsJoinedSyntaxWidthExceeded(segment.FirstToken, segment.LastToken, SegmentLengthThreshold)
                : _context.IsSyntaxWidthExceeded(segment.FirstToken, segment.LastToken, SegmentLengthThreshold);

        if (lengthExceeded || segment.Blocks.Count > 1)
        {
            return true;
        }

        return segment.Blocks.Count == 1
            && (segment.Hop?.Prefixed == true || segment.Blocks[0].Arguments.Any(HasNestedCallChain));
    }

    private bool IsSegmentMultiline(Segment segment, bool includeWidth)
    {
        SyntaxToken first = segment.FirstToken;

        foreach (BaseArgumentListSyntax block in segment.Blocks)
        {
            SyntaxToken open = block.GetFirstToken();
            SyntaxToken close = block.GetLastToken();

            if (HasStayingBreak(first, open, includeWidth)
                || _context.IsAuthoredMultiline(open, block.Arguments.GetWithSeparators(), close, includeWidth)
            )
            {
                return true;
            }

            first = close;
        }

        return HasStayingBreak(first, segment.LastToken, includeWidth);
    }

    private bool HasStayingBreak(SyntaxToken first, SyntaxToken last, bool includeWidth)
    {
        for (SyntaxToken token = first; token.SpanStart < last.SpanStart; token = _context.NextToken(token))
        {
            _context.CancellationToken.ThrowIfCancellationRequested();

            SyntaxToken next = _context.NextToken(token);

            if (next.RawKind == 0)
            {
                break;
            }

            if (!_context.OnSameLine(token, next))
            {
                SyntaxNode owner = token.Parent!;

                while (!owner.Span.Contains(next.Span))
                {
                    owner = owner.Parent!;
                }

                if (owner is MemberAccessExpressionSyntax
                        or ConditionalAccessExpressionSyntax
                        or MemberBindingExpressionSyntax
                        or InvocationExpressionSyntax
                        or ElementAccessExpressionSyntax
                        or PostfixUnaryExpressionSyntax
                    || _context.WillBeMultiline(owner, includeWidth)
                )
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool HasNestedCallChain(ArgumentSyntax argument)
    {
        if (argument.Expression is not (InvocationExpressionSyntax
            or MemberAccessExpressionSyntax
            or ConditionalAccessExpressionSyntax
            or ElementAccessExpressionSyntax
            or PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression }))
        {
            return false;
        }

        ConnectedAccessChain nested = new(argument.Expression, _context);

        return nested._segments.Count(static segment => segment.IsCall) >= 2;
    }

    private int FindBlock(SyntaxNode block)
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

    private sealed class Segment(AccessChainHop? hop, SyntaxToken firstToken)
    {
        internal AccessChainHop? Hop { get; } = hop;
        internal SyntaxToken FirstToken { get; } = firstToken;
        internal SyntaxToken LastToken { get; set; }
        internal List<BaseArgumentListSyntax> Blocks { get; } = [];
        internal bool IsCall { get; set; }
    }
}

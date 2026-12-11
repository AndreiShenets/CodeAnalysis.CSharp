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
    private const uint ArgumentLengthThreshold = 50;
    private const uint ManyArgumentsLengthThreshold = 70;

    internal static bool CanJoinLoneEquals(FormatContext context, EqualsValueClauseSyntax clause) =>
        !context.OnSameLine(clause.EqualsToken, clause.Value)
        && context.CanJoin(clause.EqualsToken);

    internal static bool CanJoinLoneEquals(FormatContext context, SyntaxToken equalsToken) =>
        context.GetTrailingTrivia(equalsToken)
            .Any(static trivia => trivia.IsKind(SyntaxKind.EndOfLineTrivia))
        && context.CanJoin(equalsToken);

    internal static bool WillChopArguments(
        FormatContext context,
        BaseArgumentListSyntax node,
        SyntaxToken opener,
        bool includeWidth
    )
    {
        if (node.Arguments.Any(argument => context.WillBeMultiline(argument, includeWidth)))
        {
            return true;
        }

        if (node.Arguments.Count >= 4
            && context.IsSyntaxWidthExceeded(
                opener,
                node.GetLastToken(),
                ManyArgumentsLengthThreshold
            )
        )
        {
            return true;
        }

        if (node.Arguments.Count >= 2
            && context.IsSyntaxWidthExceeded(
                opener,
                node.GetLastToken(),
                ArgumentLengthThreshold
            )
            && HasComplexArgument(node.Arguments)
        )
        {
            return true;
        }

        if (node.Arguments.Count >= 2
            && node.Arguments
                .Any(
                    argument =>
                        context.IsSyntaxWidthExceeded(
                            argument.GetFirstToken(),
                            argument.GetLastToken(),
                            ArgumentLengthThreshold
                        )
                )
        )
        {
            return true;
        }

        if (node.Parent
            is InvocationExpressionSyntax
            or ElementAccessExpressionSyntax
            or ElementBindingExpressionSyntax
        )
        {
            ExpressionSyntax root = ((ExpressionSyntax)node.Parent).GetAccessChainRoot();
            ConnectedAccessChain chain = context.GetAccessChain(root);

            if (chain.HasNestedCallChain(node))
            {
                return true;
            }

            if (includeWidth
                && chain.IsBlockLineExceeded(node) is { } segmentExceeded
            )
            {
                return segmentExceeded;
            }
        }

        return includeWidth
            && context.IsMaxLineLengthExceeded(opener);
    }

    private static bool HasComplexArgument(SeparatedSyntaxList<ArgumentSyntax> arguments) =>
        arguments.Any(static argument => !IsSimpleArgumentExpression(argument.Expression));

    private static bool IsSimpleArgumentExpression(ExpressionSyntax expression)
    {
        if (expression is LambdaExpressionSyntax lambda)
        {
            return lambda.ExpressionBody is { } body
                && IsSimpleNonLambdaExpression(body);
        }

        return IsSimpleNonLambdaExpression(expression);
    }

    private static bool IsSimpleNonLambdaExpression(ExpressionSyntax expression)
    {
        if (IsSimpleLeafExpression(expression))
        {
            return true;
        }

        return expression switch
        {
            BinaryExpressionSyntax binary
                when
                    binary.Kind()
                        is SyntaxKind.EqualsExpression
                        or SyntaxKind.NotEqualsExpression
                        or SyntaxKind.LessThanExpression
                        or SyntaxKind.LessThanOrEqualExpression
                        or SyntaxKind.GreaterThanExpression
                        or SyntaxKind.GreaterThanOrEqualExpression
                        or SyntaxKind.AddExpression
                        or SyntaxKind.SubtractExpression
                => IsSimpleLeafExpression(binary.Left)
                    && IsSimpleLeafExpression(binary.Right),

            BinaryExpressionSyntax isType
                when isType.IsKind(SyntaxKind.IsExpression)
                => IsSimpleLeafExpression(isType.Left),

            IsPatternExpressionSyntax isPattern
                => IsSimpleLeafExpression(isPattern.Expression)
                    && IsSimplePattern(isPattern.Pattern),

            _ => false
        };
    }

    private static bool IsSimplePattern(PatternSyntax pattern)
    {
        while (pattern is UnaryPatternSyntax unary)
        {
            pattern = unary.Pattern;
        }

        return pattern switch
        {
            TypePatternSyntax => true,
            DeclarationPatternSyntax => true,
            ConstantPatternSyntax constant => IsSimpleLeafExpression(constant.Expression),
            _ => false
        };
    }

    private static bool IsSimpleLeafExpression(ExpressionSyntax expression)
    {
        while (true)
        {
            switch (expression)
            {
                case IdentifierNameSyntax:
                case LiteralExpressionSyntax:
                case PredefinedTypeSyntax:
                case ThisExpressionSyntax:
                case BaseExpressionSyntax:
                case DefaultExpressionSyntax:
                case DeclarationExpressionSyntax:
                    return true;

                case MemberAccessExpressionSyntax memberAccess
                when memberAccess.IsKind(SyntaxKind.SimpleMemberAccessExpression):
                    expression = memberAccess.Expression;
                    continue;

                case ElementAccessExpressionSyntax elementAccess
                when
                    elementAccess.ArgumentList.Arguments.Count == 1
                    && IsSimpleIndexArgument(elementAccess.ArgumentList.Arguments[0])
                :
                    expression = elementAccess.Expression;
                    continue;

                case PrefixUnaryExpressionSyntax unary
                when
                    unary.OperatorToken.Kind()
                        is SyntaxKind.ExclamationToken
                        or SyntaxKind.MinusToken
                        or SyntaxKind.PlusToken
                        or SyntaxKind.CaretToken
                :
                    expression = unary.Operand;
                    continue;

                default:
                    return false;
            }
        }
    }

    private static bool IsSimpleIndexArgument(ArgumentSyntax argument) =>
        argument.NameColon is null
        && argument.RefKindKeyword.RawKind == 0
        && (
            IsSimpleLeafExpression(argument.Expression)
            || (
                argument.Expression is BinaryExpressionSyntax binary
                && binary.Kind()
                    is SyntaxKind.AddExpression
                    or SyntaxKind.SubtractExpression
                && IsSimpleLeafExpression(binary.Left)
                && IsSimpleLeafExpression(binary.Right)
            )
        );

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
                        ? context.HasBreakBetweenDirectParts(conditional)
                            || HopBreaks(conditional)
                        : context.StaysSeparated(conditional.Expression, conditional.OperatorToken)
                            || context.StaysSeparated(conditional.OperatorToken, conditional.WhenNotNull)
                    )
                    {
                        return true;
                    }

                    pending.Push(conditional.WhenNotNull);
                    pending.Push(conditional.Expression);
                    break;

                case PostfixUnaryExpressionSyntax bang
                when bang.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                    if (bang.Parent is MemberAccessExpressionSyntax bangAccess
                        && bangAccess.Expression == bang
                            ? context.WillBeMultiline(bang, includeWidth: false)
                            : context.StaysSeparated(bang.Operand, bang.OperatorToken)
                    )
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
            chain ??= context.GetAccessChain(node.GetAccessChainRoot());
            int hop = chain.FindCountedHop(hopOwner);

            return hop > 0
                && chain.WillBreakBefore(hop, includeWidth);
        }
    }
}

/// <summary>The portion of an access chain that each hop and attached argument list measures together.</summary>
internal sealed class ConnectedAccessChain
{
    private const uint SegmentLengthThreshold = 50;
    private const uint StaticCallHeadChainLengthThreshold = 70;
    private readonly FormatContext _context;
    private readonly ExpressionSyntax _root;
    private readonly List<Segment> _segments;

    internal ConnectedAccessChain(ExpressionSyntax root, FormatContext context)
    {
        _root = root;
        _context = context;

        ExpressionSyntax? receiver = null;
        List<AccessChainHop> hops = [];

        List<
            (
                BaseArgumentListSyntax List,
                bool IsCall,
                int HopCount
            )
        > blocks = [];

        Stack<
            (
                ExpressionSyntax? Node,
                ConditionalAccessExpressionSyntax? Conditional,
                BaseArgumentListSyntax? Block,
                AccessChainHop? Hop
            )
        > pending = new();

        pending.Push((root, null, null, null));

        while (pending.Count > 0)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            (
                ExpressionSyntax? Node,
                ConditionalAccessExpressionSyntax? Conditional,
                BaseArgumentListSyntax? Block,
                AccessChainHop? Hop
            ) part =
                pending.Pop();

            if (part.Hop is { } hop)
            {
                hops.Add(hop);
                continue;
            }

            if (part.Block is { } block)
            {
                blocks.Add(
                    (
                        block,
                        block.Parent is InvocationExpressionSyntax,
                        hops.Count
                    )
                );

                continue;
            }

            switch (part.Node)
            {
                case InvocationExpressionSyntax invocation:
                    pending.Push((null, null, invocation.ArgumentList, null));

                    pending.Push(
                        (
                            invocation.Expression,
                            part.Conditional,
                            null,
                            null
                        )
                    );

                    break;

                case ElementAccessExpressionSyntax element:
                    pending.Push((null, null, element.ArgumentList, null));
                    pending.Push((element.Expression, part.Conditional, null, null));
                    break;

                case MemberAccessExpressionSyntax member:
                    SyntaxToken leading =
                        member.Expression is PostfixUnaryExpressionSyntax bang
                        && bang.IsKind(SyntaxKind.SuppressNullableWarningExpression)
                            ? bang.OperatorToken
                            : member.OperatorToken;

                    pending.Push(
                        (
                            null,
                            null,
                            null,
                            new AccessChainHop(member, leading, member.OperatorToken)
                        )
                    );

                    pending.Push((member.Expression, part.Conditional, null, null));
                    break;

                case PostfixUnaryExpressionSyntax postfix
                when postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                    pending.Push((postfix.Operand, part.Conditional, null, null));
                    break;

                case ConditionalAccessExpressionSyntax conditional:
                    pending.Push((conditional.WhenNotNull, conditional, null, null));

                    pending.Push(
                        (
                            conditional.Expression,
                            part.Conditional,
                            null,
                            null
                        )
                    );

                    break;

                case MemberBindingExpressionSyntax binding
                when part.Conditional is { } conditional:
                    hops.Add(new AccessChainHop(conditional, conditional.OperatorToken, binding.OperatorToken));
                    break;

                case ElementBindingExpressionSyntax binding:
                    blocks.Add((binding.ArgumentList, false, hops.Count));
                    break;

                default:
                    if (part.Conditional is null)
                    {
                        receiver = part.Node;
                    }

                    break;
            }
        }

        int staticHopCount = 0;

        int firstBlockHopCount =
            blocks.Count == 0
                ? int.MaxValue
                : blocks[0].HopCount;

        bool skipLoneInlineHop =
            hops.Count == 1
            && blocks.Count == 0
            && !context.IsLineLeading(hops[0].LeadingToken);

        while (
            !skipLoneInlineHop
            && staticHopCount < hops.Count
            && staticHopCount + 1 < firstBlockHopCount
            && hops[staticHopCount].Owner is MemberAccessExpressionSyntax access
            && context.IsStaticPath(access)
        )
        {
            staticHopCount++;
        }

        _segments =
            [
                new Segment(
                    null,
                    root.GetFirstToken(),
                    staticHopCount == 0
                        ? receiver
                        : null
                )
            ];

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

        foreach (
            (
                BaseArgumentListSyntax block,
                bool isCall,
                int hopCount
            )
            in blocks
        )
        {
            Segment segment = _segments[Math.Max(0, hopCount - staticHopCount)];

            if (segment.Blocks.Count == 0)
            {
                segment.IsCall = isCall;
            }

            segment.Blocks.Add(block);
        }
    }

    internal uint GetHopIndentOffset() =>
        StartsWithLeadingMultilineDelimitedHead()
            ? 0u
            : 1u;

    internal bool CanAlignInParenthesizedHeader(bool includeWidth) =>
        _segments.Count > 1
        && !IsSegmentMultiline(_segments[0], includeWidth)
        && WillBreakBefore(1, includeWidth);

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
        FindBlock(block) > 0
        && ((BaseArgumentListSyntax)block).Arguments.Any(HasNestedCallChain);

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
                || HasBreakingHeadBlock(_segments[0])
                || IsComplex(_segments[1], includeWidth)
                || IsStaticCallHeadExceeded()
                || (
                    includeWidth
                    && _context.IsMaxLineLengthExceeded(
                        _root.GetFirstToken(),
                        _context.Root,
                        _segments[1].LastToken
                    )
                )
            );
    }

    private static bool HasBreakingHeadBlock(Segment head)
    {
        if (head.Blocks.Count == 0)
        {
            return false;
        }

        if (head.Blocks.Count > 1
            || head.Blocks[0] is not BracketedArgumentListSyntax brackets
            || brackets.Arguments.Count != 1
        )
        {
            return true;
        }

        ArgumentSyntax argument = brackets.Arguments[0];

        return argument.NameColon is not null
            || argument.RefKindKeyword.RawKind != 0
            || !IsSimpleIndexExpression(argument.Expression);
    }

    private static bool IsSimpleIndexExpression(ExpressionSyntax expression) =>
        expression switch
        {
            IdentifierNameSyntax => true,
            LiteralExpressionSyntax => true,

            PrefixUnaryExpressionSyntax unary
                when
                    unary.OperatorToken.IsKind(SyntaxKind.CaretToken)
                    || unary.OperatorToken.IsKind(SyntaxKind.MinusToken)
                => unary.Operand is IdentifierNameSyntax or LiteralExpressionSyntax,

            _ => false
        };

    internal bool WillReceiverChopForWidth(int index) =>
        _segments.Count == 2
        && index == 1
        && !WillBreakBefore(index, includeWidth: true)
        && _segments[0].Blocks.Any(
            block =>
                block is ArgumentListSyntax
                && _context.WillBeMultiline(block)
        );

    internal bool? IsBlockLineExceeded(BaseArgumentListSyntax block)
    {
        int index = FindBlock(block);

        if (index < 0 || !WillExpand(includeWidth: true))
        {
            return null;
        }

        int start = index;

        while (
            start > 0
            && !WillBreakBefore(start, includeWidth: true)
        )
        {
            start--;
        }

        int end = index + 1;

        while (
            end < _segments.Count
            && !WillBreakBefore(end, includeWidth: true)
        )
        {
            end++;
        }

        SyntaxToken first = _segments[start].FirstToken;

        SyntaxToken last =
            end == _segments.Count
                ? default
                : _context.PreviousToken(_segments[end].FirstToken);

        if (!_context.OnSameLine(first, block.GetFirstToken()))
        {
            return null;
        }

        if (start == 0)
        {
            return last.RawKind == 0
                ? _context.IsMaxLineLengthExceeded(first)
                : _context.IsMaxLineLengthExceeded(first, _context.Root, last);
        }

        long indent = (long)(_context.GetBaseline(_root) + GetHopIndentOffset()) * _context.Options.IndentSize;
        uint maximum = _context.Options.MaxLineLength;

        return indent > maximum
            || _context.IsSyntaxWidthExceeded(first, last, (uint)(maximum - indent));
    }

    private bool StartsWithLeadingMultilineDelimitedHead()
    {
        bool leading =
            _context.IsLeading(_root)
            || (
                _root.Parent is AwaitExpressionSyntax awaitExpression
                && _context.IsLeading(awaitExpression)
            );

        if (!leading)
        {
            return false;
        }

        Segment head = _segments[0];
        SyntaxToken closing = GetHeadClosingToken(head);

        if (!IsDelimitedToken(closing))
        {
            return false;
        }

        return IsSegmentMultiline(head, includeWidth: false)
            || (
                closing.Parent is { } closingOwner
                && _context.WillBeMultiline(closingOwner, includeWidth: false)
            );
    }

    private static bool IsDelimitedHead(Segment head) =>
        IsDelimitedToken(GetHeadClosingToken(head));

    private static SyntaxToken GetHeadClosingToken(Segment head)
    {
        SyntaxToken last = head.LastToken;

        if (last.IsKind(SyntaxKind.ExclamationToken)
            && last.Parent is PostfixUnaryExpressionSyntax postfix
            && postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression)
        )
        {
            return postfix.Operand.GetLastToken();
        }

        return last;
    }

    private static bool IsDelimitedToken(SyntaxToken token) =>
        token.Kind()
            is SyntaxKind.CloseBraceToken
            or SyntaxKind.CloseBracketToken
            or SyntaxKind.CloseParenToken;

    private bool WillExpand(bool includeWidth)
    {
        bool hasSingleTerminalCall =
            TryGetSingleTerminalCall(
                out SyntaxToken terminalCallOpener,
                out ArgumentListSyntax terminalArguments
            );

        switch (_segments.Count)
        {
            case 1:
                return false;

            case 2:
                return IsDelimitedHead(_segments[0])
                    && IsSegmentMultiline(_segments[0], includeWidth);

            case 3:
                if (CountCallSegments() >= 2
                    && _context.IsSyntaxWidthExceeded(
                        _root.GetFirstToken(),
                        _root.GetLastToken(),
                        SegmentLengthThreshold
                    )
                    && (
                        _context.IsSyntaxWidthExceeded(
                            _root.GetFirstToken(),
                            _root.GetLastToken(),
                            StaticCallHeadChainLengthThreshold
                        )
                        || !HasStaticCallHead()
                        || _context.IsSyntaxWidthExceeded(
                            _root.GetFirstToken(),
                            _segments[1].LastToken,
                            SegmentLengthThreshold
                        )
                    )
                )
                {
                    return true;
                }

                break;

            case > 3:
                SyntaxToken widthEnd =
                    hasSingleTerminalCall
                        ? terminalCallOpener
                        : _root.GetLastToken();

                if (CountCallSegments() >= 2
                    || _context.IsSyntaxWidthExceeded(
                        _root.GetFirstToken(),
                        widthEnd,
                        SegmentLengthThreshold
                    )
                )
                {
                    return true;
                }

                break;
        }

        for (int index = 1; index < _segments.Count; index++)
        {
            if (IsSeparated(_segments[index].Hop!))
            {
                return true;
            }
        }

        int lastComplexIndex =
            hasSingleTerminalCall
                ? _segments.Count - 1
                : _segments.Count;

        for (int index = 0; index < lastComplexIndex; index++)
        {
            if (IsComplex(_segments[index], includeWidth))
            {
                return true;
            }
        }

        if (hasSingleTerminalCall)
        {
            Segment last = _segments[_segments.Count - 1];

            if (HasStayingBreak(last.FirstToken, terminalCallOpener, includeWidth)
                || _context.IsSyntaxWidthExceeded(
                    last.FirstToken,
                    terminalCallOpener,
                    SegmentLengthThreshold
                )
            )
            {
                return true;
            }
        }

        if (!includeWidth)
        {
            return false;
        }

        SyntaxToken first = _root.GetFirstToken();

        if (hasSingleTerminalCall
            && terminalArguments.Arguments.Count > 0
        )
        {
            return _context.IsMaxLineLengthExceeded(first, _context.Root, terminalCallOpener);
        }

        return _context.IsMaxLineLengthExceeded(first);
    }

    private bool TryGetSingleTerminalCall(
        out SyntaxToken opener,
        out ArgumentListSyntax argumentList
    )
    {
        if (_segments.Count >= 3 && CountCallSegments() == 1)
        {
            Segment last = _segments[_segments.Count - 1];

            if (last.IsCall
                && last.Blocks.Count == 1
                && last.Blocks[0] is ArgumentListSyntax args
            )
            {
                opener = args.OpenParenToken;
                argumentList = args;

                return true;
            }
        }

        opener = default;
        argumentList = null!;

        return false;
    }

    private bool HasStaticCallHead() =>
        _segments.Count >= 2
        && _segments[1].IsCall
        && _segments[1].Hop!.Owner is MemberAccessExpressionSyntax firstHop
        && _context.IsStaticPath(firstHop.Expression);

    private bool IsStaticCallHeadExceeded() =>
        _segments.Count == 3
        && _segments[1].IsCall
        && CountCallSegments() >= 2
        && _context.IsSyntaxWidthExceeded(
            _root.GetFirstToken(),
            _segments[1].LastToken,
            SegmentLengthThreshold
        )
        && HasStaticCallHead();

    private int CountCallSegments()
    {
        int calls = 0;

        foreach (Segment segment in _segments)
        {
            if (segment.IsCall)
            {
                calls++;
            }
        }

        return calls;
    }

    private bool IsSeparated(AccessChainHop hop) =>
        _context.IsLineLeading(hop.LeadingToken);

    private bool IsComplex(Segment segment, bool includeWidth)
    {
        if (IsSegmentMultiline(segment, includeWidth))
        {
            return true;
        }

        bool lengthExceeded =
            _context.SpansLines(segment.FirstToken, segment.LastToken)
                ? _context.IsSyntaxWidthExceeded(segment.FirstToken, segment.LastToken, SegmentLengthThreshold)
                : _context.IsSyntaxWidthExceeded(segment.FirstToken, segment.LastToken, SegmentLengthThreshold);

        if (lengthExceeded || segment.Blocks.Count > 1)
        {
            return true;
        }

        return segment.Blocks.Count == 1
            && segment.Blocks[0].Arguments.Any(HasNestedCallChain);
    }

    private bool IsSegmentMultiline(Segment segment, bool includeWidth)
    {
        if (segment.Receiver is { } receiver
            && IsDelimitedToken(receiver.GetLastToken())
            && _context.WillBeMultiline(receiver, includeWidth)
        )
        {
            return true;
        }

        SyntaxToken first = segment.FirstToken;

        foreach (BaseArgumentListSyntax block in segment.Blocks)
        {
            SyntaxToken open = block.GetFirstToken();
            SyntaxToken close = block.GetLastToken();

            if (HasStayingBreak(first, open, includeWidth)
                || _context.IsAuthoredMultiline(
                    open,
                    block.Arguments.GetWithSeparators(),
                    close,
                    includeWidth
                )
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

                if (
                    owner
                        is MemberAccessExpressionSyntax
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

    internal bool HasNestedCallChain(ArgumentSyntax argument)
    {
        if (
            argument.Expression is not (
                InvocationExpressionSyntax
                or MemberAccessExpressionSyntax
                or ConditionalAccessExpressionSyntax
                or ElementAccessExpressionSyntax
                or PostfixUnaryExpressionSyntax {
                    RawKind: (int)SyntaxKind.SuppressNullableWarningExpression
                }
            )
        )
        {
            return false;
        }

        // Static hops only precede the first block, so distinct call-segment count depends only on syntax.
        int hopCount = 0;
        int callSegmentCount = 0;
        int lastBlockHop = -1;

        Stack<
            (
                ExpressionSyntax? Node,
                bool IsCall,
                bool IsBlock,
                bool IsHop
            )
        > pending = new();

        pending.Push((argument.Expression, false, false, false));

        while (pending.Count > 0)
        {
            _context.CancellationToken.ThrowIfCancellationRequested();

            (
                ExpressionSyntax? node,
                bool isCall,
                bool isBlock,
                bool isHop
            )
                = pending.Pop();

            if (isHop)
            {
                hopCount++;
                continue;
            }

            if (isBlock)
            {
                if (hopCount != lastBlockHop)
                {
                    lastBlockHop = hopCount;

                    if (isCall && ++callSegmentCount >= 2)
                    {
                        return true;
                    }
                }

                continue;
            }

            switch (node)
            {
                case InvocationExpressionSyntax invocation:
                    pending.Push((null, true, true, false));
                    pending.Push((invocation.Expression, false, false, false));
                    break;

                case ElementAccessExpressionSyntax element:
                    pending.Push((null, false, true, false));
                    pending.Push((element.Expression, false, false, false));
                    break;

                case MemberAccessExpressionSyntax member:
                    pending.Push((null, false, false, true));
                    pending.Push((member.Expression, false, false, false));
                    break;

                case PostfixUnaryExpressionSyntax postfix
                when postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                    pending.Push((postfix.Operand, false, false, false));
                    break;

                case ConditionalAccessExpressionSyntax conditional:
                    pending.Push((conditional.WhenNotNull, false, false, false));
                    pending.Push((conditional.Expression, false, false, false));
                    break;

                case MemberBindingExpressionSyntax:
                    hopCount++;
                    break;

                case ElementBindingExpressionSyntax:
                    if (hopCount != lastBlockHop)
                    {
                        lastBlockHop = hopCount;
                    }

                    break;
            }
        }

        return false;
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

    private sealed class Segment(
        AccessChainHop? hop,
        SyntaxToken firstToken,
        ExpressionSyntax? receiver = null
    )
    {
        internal AccessChainHop? Hop { get; } = hop;
        internal SyntaxToken FirstToken { get; } = firstToken;
        internal ExpressionSyntax? Receiver { get; } = receiver;
        internal SyntaxToken LastToken { get; set; }
        internal List<BaseArgumentListSyntax> Blocks { get; } = [];
        internal bool IsCall { get; set; }
    }
}

using System.Collections.Generic;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Shared header and body placement for anonymous functions.</summary>
/// <example>
/// <code>
/// // Before:
///         x => { return x; }
/// // After:
///         x =>
///         {
///             return x;
///         }
/// </code>
/// </example>
internal static class AnonymousFunctionExpressionFormatter
{
    internal static void ReformatLayout(
        AnonymousFunctionExpressionSyntax node,
        FormatContext context,
        IReadOnlyList<SyntaxNodeOrToken> header
    )
    {
        uint indentCount = context.GetBaseline(node);
        (ParameterListSyntax? list, TypeSyntax? returnType, SyntaxToken joinedOpener) = GetSignature(node);
        bool multilineReturnType = context.ReturnTypeStaysMultiline(returnType);

        if (joinedOpener.RawKind != 0 && !multilineReturnType)
        {
            _ = context.JoinWhitespaceOnly(context.PreviousToken(joinedOpener), joinedOpener, InlineSeparator.Space);
        }

        PlaceStructure(node, context, header, list, returnType, multilineReturnType, indentCount);

        if (list is { } parameters && FitsAfterParameterChopping(node, context, header[0], parameters, indentCount))
        {
            return;
        }

        int lastWidthPart = header.Count - 1 - (node is AnonymousMethodExpressionSyntax { ParameterList: not null } ? 1 : 0);

        for (int index = lastWidthPart; index > 0; index--)
        {
            SyntaxNodeOrToken part = header[index];
            SyntaxToken first = context.FirstToken(part);
            bool multiline = part.AsNode() is { } child && (context.IsMultiline(child) || context.WillBeMultiline(child));

            if (!context.OnSameLine(header[index - 1], part)
                || !context.IsMaxLineLengthExceeded(first)
                || (!multiline && context.FollowsNarrowLeftPart(first))
            )
            {
                continue;
            }

            _ = context.ReformatBoundary(
                header[index - 1],
                part,
                BoundaryLayout.Structural(indentCount + 1, breakRequired: true)
            );

            PlaceStructure(node, context, header, list, returnType, multilineReturnType, indentCount);
        }
    }

    internal static bool WillBeMultiline(
        AnonymousFunctionExpressionSyntax node,
        FormatContext context,
        IReadOnlyList<SyntaxNodeOrToken> header,
        bool includeWidth
    )
    {
        if (node.ChildNodes().Any(child => context.WillBeMultiline(child, includeWidth)))
        {
            return true;
        }

        (ParameterListSyntax? list, TypeSyntax? returnType, SyntaxToken joinedOpener) = GetSignature(node);
        bool multilineReturnType = context.ReturnTypeStaysMultiline(returnType);
        SyntaxNodeOrToken previous = default;

        foreach (SyntaxNodeOrToken part in node.ChildNodesAndTokens())
        {
            if (previous.RawKind != 0 && !context.OnSameLine(previous, part))
            {
                bool joinedList = context.FirstToken(part) == joinedOpener && !multilineReturnType && context.CanJoin(part);

                bool joinedExpression =
                    node is LambdaExpressionSyntax lambda
                    && part.Is(lambda.ExpressionBody)
                    && context.IsLineLeading(lambda.ArrowToken)
                    && context.CanJoin(part);

                if (!joinedList && !joinedExpression)
                {
                    return true;
                }
            }

            previous = part;
        }

        if (multilineReturnType
            || (
                node.Block is { } block
                && RequiresSeparatedBlock(node, context, header[0], list, block, includeWidth)
            )
        )
        {
            return true;
        }

        if (!includeWidth)
        {
            return false;
        }

        if (node is LambdaExpressionSyntax { ExpressionBody: { } expression } expressionLambda
            && ShouldMoveArrow(expressionLambda, expression, context)
        )
        {
            return true;
        }

        if (list is not null && FitsAfterParameterChopping(node, context, header[0], list, context.GetBaseline(node)))
        {
            return false;
        }

        int lastWidthPart = header.Count - 1 - (node is AnonymousMethodExpressionSyntax { ParameterList: not null } ? 1 : 0);

        for (int index = lastWidthPart; index > 0; index--)
        {
            SyntaxToken first = context.FirstToken(header[index]);

            if (context.OnSameLine(header[index - 1], header[index])
                && context.IsMaxLineLengthExceeded(first)
                && (context.IsMultiline(header[index]) || !context.FollowsNarrowLeftPart(first))
            )
            {
                return true;
            }
        }

        return node.GetAttributeLists().Count > 0 && context.IsMaxLineLengthExceeded(node.GetFirstToken());
    }

    internal static (SyntaxNodeOrToken Source, uint Offset) GetLambdaChildBaseline(
        LambdaExpressionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    )
    {
        bool leadingArrow = context.IsLineLeading(parent.ArrowToken);

        if (child.Is(parent.Block) && leadingArrow)
        {
            return (parent.ArrowToken, 0);
        }

        if (context.GetAttachedChildBaseline(parent, child) is { } attached)
        {
            return attached;
        }

        bool lineLeading = context.IsLineLeading(child);

        if (parent is ParenthesizedLambdaExpressionSyntax { ReturnType: { } type } lambda
            && child.Is(lambda.ParameterList)
            && lineLeading
            && context.IsMultilineReturnType(type)
        )
        {
            return (type, 0);
        }

        if (child.Is(parent.ArrowToken) && lineLeading)
        {
            return (GetName(parent), 1);
        }

        if (child.Is(parent.ExpressionBody) && leadingArrow)
        {
            return (parent.ArrowToken, lineLeading ? 1u : 0u);
        }

        return context.GetDefaultChildBaseline(parent, child);
    }

    private static void PlaceStructure(
        AnonymousFunctionExpressionSyntax node,
        FormatContext context,
        IReadOnlyList<SyntaxNodeOrToken> header,
        ParameterListSyntax? list,
        TypeSyntax? returnType,
        bool multilineReturnType,
        uint indentCount
    )
    {
        _ = context.ReformatBoundaries(header, BoundaryLayout.Structural(indentCount + 1, breakRequired: false));

        if (multilineReturnType && returnType is not null && list is not null)
        {
            if (node.Modifiers.Count > 0)
            {
                _ = context.ReformatBoundary(
                    node.Modifiers.Last(),
                    returnType,
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: true)
                );
            }

            uint typeIndentCount = indentCount + (node.Modifiers.Count > 0 ? 1u : 0u);

            _ = context.ReformatBoundary(
                returnType,
                list,
                BoundaryLayout.Structural(typeIndentCount, breakRequired: true)
            );
        }

        PlaceAttributes(node, context, list, indentCount);
        PlaceBody(node, context, header, list, indentCount);
        PlaceAttributes(node, context, list, indentCount);
    }

    private static void PlaceAttributes(
        AnonymousFunctionExpressionSyntax node,
        FormatContext context,
        ParameterListSyntax? list,
        uint indentCount
    )
    {
        SyntaxList<AttributeListSyntax> attributes = node.GetAttributeLists();

        if (attributes.Count == 0)
        {
            return;
        }

        bool split =
            context.IsMultilineAfterEmptyJoin(
                context.NextToken(attributes.Last().CloseBracketToken),
                node.GetLastToken(),
                list
            )
            || context.IsMaxLineLengthExceeded(attributes[0].OpenBracketToken);

        _ = context.NormalizeAttributeSequence(node, indentCount, split);
    }

    private static void PlaceBody(
        AnonymousFunctionExpressionSyntax node,
        FormatContext context,
        IReadOnlyList<SyntaxNodeOrToken> header,
        ParameterListSyntax? list,
        uint indentCount
    )
    {
        SyntaxNodeOrToken last = header[header.Count - 1];

        if (node is LambdaExpressionSyntax lambda)
        {
            SyntaxToken arrow = lambda.ArrowToken;
            bool arrowLeading = context.IsLineLeading(arrow);
            uint arrowIndent = GetHeaderLineIndent(node, context, header[0], context.FirstToken(last), indentCount) + 1;
            bool moveArrow = lambda.ExpressionBody is { } body && ShouldMoveArrow(lambda, body, context);

            _ = context.ReformatBoundary(last, arrow, BoundaryLayout.Structural(arrowIndent, moveArrow));

            if (lambda.ExpressionBody is { } expression)
            {
                bool leading = arrowLeading || moveArrow;

                if (leading)
                {
                    _ = context.JoinWhitespaceOnly(arrow, expression, InlineSeparator.Space);
                }

                bool expressionBreak =
                    !leading
                    && context.OnSameLine(arrow, expression)
                    && context.WillBeMultiline(expression);

                uint expressionIndent = leading ? arrowIndent + 1 : indentCount + 1;

                _ = context.ReformatBoundary(
                    arrow,
                    expression,
                    BoundaryLayout.Structural(expressionIndent, expressionBreak)
                );
            }
            else if (lambda.Block is { } block)
            {
                bool breakRequired =
                    arrowLeading || RequiresSeparatedBlock(node, context, header[0], list, block, includeWidth: true);

                _ = context.ReformatBoundary(
                    arrow,
                    block,
                    BoundaryLayout.Structural(arrowLeading ? arrowIndent : indentCount, breakRequired)
                );
            }
        }
        else if (node.Block is { } block)
        {
            bool breakRequired = RequiresSeparatedBlock(node, context, header[0], list, block, includeWidth: true);

            _ = context.ReformatBoundary(last, block, BoundaryLayout.Structural(indentCount, breakRequired));
        }
    }

    private static bool ShouldMoveArrow(LambdaExpressionSyntax lambda, ExpressionSyntax expression, FormatContext context)
    {
        SyntaxToken arrow = lambda.ArrowToken;

        if (context.IsLineLeading(arrow) || !context.OnSameLine(arrow, expression))
        {
            return false;
        }

        bool singleLine = !context.IsMultiline(expression);

        if (!singleLine && context.WillBeMultiline(expression, includeWidth: false))
        {
            return false;
        }

        bool exceeds =
            singleLine
                ? context.IsMaxLineLengthExceeded(arrow)
                : context.IsJoinedMaxLineLengthExceeded(arrow, expression.GetLastToken());

        return (context.SignatureStaysMultiline(lambda) && context.HasMultilineSignature(lambda))
            || (exceeds && !context.FollowsNarrowLeftPart(arrow));
    }

    private static bool RequiresSeparatedBlock(
        AnonymousFunctionExpressionSyntax node,
        FormatContext context,
        SyntaxNodeOrToken firstHeader,
        ParameterListSyntax? list,
        BlockSyntax block,
        bool includeWidth
    ) =>
        IsMultilineAfterHeaderJoins(node, context, context.FirstToken(firstHeader), list)
        || context.WillBeMultiline(block, includeWidth)
        || (includeWidth && context.IsMaxLineLengthExceeded(block.OpenBraceToken));

    /// <summary>
    /// Tests whether the function spans lines once its whitespace-only break before a joining parameter opener and
    /// an empty parameter list join.
    /// </summary>
    /// <example><c>delegate</c> / <c>(int x) { }</c>: false.</example>
    private static bool IsMultilineAfterHeaderJoins(
        AnonymousFunctionExpressionSyntax node,
        FormatContext context,
        SyntaxToken first,
        ParameterListSyntax? list
    )
    {
        (_, TypeSyntax? returnType, SyntaxToken joinedOpener) = GetSignature(node);
        SyntaxToken last = node.GetLastToken();

        bool joinsOpener =
            joinedOpener.RawKind != 0
            && joinedOpener != first
            && context.CanJoin(joinedOpener)
            && !context.ReturnTypeStaysMultiline(returnType);

        return joinsOpener
            ? context.SpansLines(first, context.PreviousToken(joinedOpener))
                || context.IsMultilineAfterEmptyJoin(joinedOpener, last, list)
            : context.IsMultilineAfterEmptyJoin(first, last, list);
    }

    private static uint GetHeaderLineIndent(
        AnonymousFunctionExpressionSyntax node,
        FormatContext context,
        SyntaxNodeOrToken firstHeader,
        SyntaxToken token,
        uint indentCount
    )
    {
        SyntaxToken first = context.FirstToken(firstHeader);

        if (context.OnSameLine(first, token)
            || (
                node is ParenthesizedLambdaExpressionSyntax { ReturnType: { } type }
                && type.GetFirstToken() == first
                && context.IsMultilineReturnType(type)
            )
        )
        {
            return indentCount;
        }

        return indentCount + 1;
    }

    private static bool FitsAfterParameterChopping(
        AnonymousFunctionExpressionSyntax node,
        FormatContext context,
        SyntaxNodeOrToken firstHeader,
        ParameterListSyntax list,
        uint indentCount
    )
    {
        SyntaxToken opener = list.OpenParenToken;

        return list.Parameters.Count > 0
            && (!context.IsMultiline(list) || context.WillBeMultiline(list))
            && context.GetTrailingTrivia(opener).All(static trivia =>
                trivia.IsKind(SyntaxKind.WhitespaceTrivia) || trivia.IsKind(SyntaxKind.EndOfLineTrivia)
            )
            && !context.IsMaxLineLengthExceeded(
                opener,
                context.Gaps.Root,
                GetHeaderLineIndent(node, context, firstHeader, opener, indentCount),
                opener
            );
    }

    private static SyntaxNode GetName(LambdaExpressionSyntax lambda) =>
        lambda is ParenthesizedLambdaExpressionSyntax parenthesized
            ? parenthesized.ParameterList
            : ((SimpleLambdaExpressionSyntax)lambda).Parameter;

    private static (ParameterListSyntax? List, TypeSyntax? ReturnType, SyntaxToken JoinedOpener) GetSignature(
        AnonymousFunctionExpressionSyntax node
    ) =>
        node switch
        {
            ParenthesizedLambdaExpressionSyntax lambda => (
                lambda.ParameterList,
                lambda.ReturnType,
                lambda.Modifiers.Count > 0 || lambda.ReturnType is not null ? lambda.ParameterList.OpenParenToken : default
            ),
            AnonymousMethodExpressionSyntax { ParameterList: { } list } => (list, null, list.OpenParenToken),
            _ => (null, null, default)
        };
}

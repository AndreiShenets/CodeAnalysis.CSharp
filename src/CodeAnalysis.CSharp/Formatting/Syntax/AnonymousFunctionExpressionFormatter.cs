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
    /// <summary>
    /// Joins a whitespace-only break before the parameter opener that follows a return type or a modifier, unless
    /// the return type will be multiline, and a leading lambda arrow to its expression body.
    /// </summary>
    internal static void Join(AnonymousFunctionExpressionSyntax node, FormatContext context)
    {
        (
            _,
            TypeSyntax? returnType,
            SyntaxToken joinedOpener
        )
            = GetSignature(node);

        if (joinedOpener.RawKind != 0
            && !context.ReturnTypeStaysMultiline(returnType)
        )
        {
            _ = context.JoinWhitespaceOnly(
                context.PreviousToken(joinedOpener),
                joinedOpener,
                InlineSeparator.Space
            );
        }

        if (
            node
                is LambdaExpressionSyntax {
                    ExpressionBody: { } expression
                } lambda
            && context.IsLineLeading(lambda.ArrowToken)
            && !context.RequiresLeadingLine(expression)
        )
        {
            _ = context.JoinWhitespaceOnly(lambda.ArrowToken, expression, InlineSeparator.Space);
        }
    }

    internal static void ReformatLayout(
        AnonymousFunctionExpressionSyntax node,
        FormatContext context,
        IReadOnlyList<SyntaxNodeOrToken> header
    )
    {
        uint indentCount = context.GetBaseline(node);

        (
            ParameterListSyntax? list,
            TypeSyntax? returnType,
            _
        )
            = GetSignature(node);

        bool multilineReturnType = context.ReturnTypeStaysMultiline(returnType);

        PlaceStructure(
            node,
            context,
            header,
            list,
            returnType,
            multilineReturnType,
            indentCount
        );

        if (list is { } parameters
            && FitsAfterParameterChopping(node, context, header[0], parameters, indentCount)
        )
        {
            return;
        }

        int lastWidthPart =
            header.Count
            - 1
            - (
                node is AnonymousMethodExpressionSyntax {
                    ParameterList: not null
                }
                    ? 1
                    : 0
            );

        SyntaxToken opener =
            multilineReturnType
            || list is not { Parameters.Count: > 0 }
                ? default
                : GetSignature(node).JoinedOpener;

        int openerPart = -1;

        // A width break before a choppable parameter list's opener is decided last, once the parts before it have
        // broken: chopping the parameters may make it unnecessary.
        for (int index = lastWidthPart; index > 0; index--)
        {
            if (opener.RawKind != 0
                && context.FirstToken(header[index]) == opener
            )
            {
                openerPart = index;
                continue;
            }

            BreakForWidth(index);
        }

        bool fitsAfterChopping =
            list is { } choppedParameters
            && FitsAfterParameterChopping(node, context, header[0], choppedParameters, indentCount);

        if (openerPart > 0 && !fitsAfterChopping)
        {
            BreakForWidth(openerPart);
        }

        void BreakForWidth(int index)
        {
            SyntaxNodeOrToken part = header[index];
            SyntaxToken first = context.FirstToken(part);

            bool multiline =
                part.AsNode() is { } child
                && context.WillBeMultiline(child);

            if (!context.OnSameLine(header[index - 1], part)
                || !context.IsMaxLineLengthExceeded(first)
                || (!multiline && context.FollowsNarrowLeftPart(first))
            )
            {
                return;
            }

            _ = context.ReformatBoundary(
                header[index - 1],
                part,
                BoundaryLayout.Structural(indentCount + 1, breakRequired: true)
            );

            PlaceStructure(
                node,
                context,
                header,
                list,
                returnType,
                multilineReturnType,
                indentCount
            );
        }
    }

    internal static bool WillBeMultiline(
        AnonymousFunctionExpressionSyntax node,
        FormatContext context,
        IReadOnlyList<SyntaxNodeOrToken> header,
        bool includeWidth
    )
    {
        if (
            node.ChildNodes()
                .Any(child => context.WillBeMultiline(child, includeWidth))
        )
        {
            return true;
        }

        (
            ParameterListSyntax? list,
            TypeSyntax? returnType,
            _
        )
            = GetSignature(node);

        bool multilineReturnType = context.ReturnTypeStaysMultiline(returnType);

        if (context.HasBreakBetweenDirectParts(node))
        {
            return true;
        }

        if (multilineReturnType
            || (
                node.Block is { } block
                && RequiresSeparatedBlock(node, context, header[0], block, includeWidth)
            )
            || context.WillSplitAttributeSequence(node, includeWidth)
        )
        {
            return true;
        }

        if (!includeWidth)
        {
            return false;
        }

        if (
            node is LambdaExpressionSyntax {
                ExpressionBody: { } expression
            } expressionLambda
            && ShouldMoveArrow(expressionLambda, expression, context)
        )
        {
            return true;
        }

        if (list is not null
            && FitsAfterParameterChopping(
                node,
                context,
                header[0],
                list,
                context.GetBaseline(node)
            )
        )
        {
            return false;
        }

        int lastWidthPart =
            header.Count
            - 1
            - (
                node is AnonymousMethodExpressionSyntax {
                    ParameterList: not null
                }
                    ? 1
                    : 0
            );

        for (int index = lastWidthPart; index > 0; index--)
        {
            SyntaxToken first = context.FirstToken(header[index]);

            if (context.OnSameLine(header[index - 1], header[index])
                && context.IsMaxLineLengthExceeded(first)
                && (
                    (
                        header[index].AsNode() is { } part
                        && context.WillBeMultiline(part, includeWidth: false)
                    )
                    || !context.FollowsNarrowLeftPart(first)
                )
            )
            {
                return true;
            }
        }

        return false;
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

        if (
            parent is ParenthesizedLambdaExpressionSyntax {
                ReturnType: { } type
            } lambda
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
        _ = context.ReformatBoundaries(
            header,
            BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
        );

        if (multilineReturnType
            && returnType is not null
            && list is not null
        )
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

        PlaceAttributes(node, context, indentCount);
        PlaceBody(node, context, header, indentCount);
        PlaceAttributes(node, context, indentCount);
    }

    private static void PlaceAttributes(
        AnonymousFunctionExpressionSyntax node,
        FormatContext context,
        uint indentCount
    )
    {
        SyntaxList<AttributeListSyntax> attributes = node.GetAttributeLists();

        if (attributes.Count == 0)
        {
            return;
        }

        bool split =
            context.SpansLines(
                context.NextToken(attributes.Last().CloseBracketToken),
                node.GetLastToken()
            )
            || context.WillSplitAttributeSequence(node, includeWidth: true);

        _ = context.NormalizeAttributeSequence(node, indentCount, split);
    }

    private static void PlaceBody(
        AnonymousFunctionExpressionSyntax node,
        FormatContext context,
        IReadOnlyList<SyntaxNodeOrToken> header,
        uint indentCount
    )
    {
        SyntaxNodeOrToken last = header[header.Count - 1];

        if (node is LambdaExpressionSyntax lambda)
        {
            SyntaxToken arrow = lambda.ArrowToken;
            bool arrowLeading = context.IsLineLeading(arrow);

            uint arrowIndent =
                GetHeaderLineIndent(
                    node,
                    context,
                    header[0],
                    context.FirstToken(last),
                    indentCount
                )
                + 1;

            bool moveArrow =
                lambda.ExpressionBody is { } body
                && ShouldMoveArrow(lambda, body, context);

            _ = context.ReformatBoundary(
                last,
                arrow,
                BoundaryLayout.Structural(arrowIndent, moveArrow)
            );

            if (lambda.ExpressionBody is { } expression)
            {
                bool leading = arrowLeading || moveArrow;

                bool expressionBreak =
                    leading
                        ? context.RequiresLeadingLine(expression)
                        : context.OnSameLine(arrow, expression)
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
                    arrowLeading
                    || RequiresSeparatedBlock(node, context, header[0], block, includeWidth: true);

                _ = context.ReformatBoundary(
                    arrow,
                    block,
                    BoundaryLayout.Structural(
                        arrowLeading ? arrowIndent : indentCount,
                        breakRequired
                    )
                );
            }
        }
        else if (node.Block is { } block)
        {
            bool breakRequired = RequiresSeparatedBlock(node, context, header[0], block, includeWidth: true);

            _ = context.ReformatBoundary(
                last,
                block,
                BoundaryLayout.Structural(indentCount, breakRequired)
            );
        }
    }

    private static bool ShouldMoveArrow(
        LambdaExpressionSyntax lambda,
        ExpressionSyntax expression,
        FormatContext context
    )
    {
        SyntaxToken arrow = lambda.ArrowToken;

        if (context.IsLineLeading(arrow)
            || !context.OnSameLine(arrow, expression)
        )
        {
            return false;
        }

        bool exceeds =
            context.OnSameLine(arrow, expression.GetLastToken())
            && context.IsMaxLineLengthExceeded(arrow);

        return
            (
                context.SignatureStaysMultiline(lambda)
                && context.HasMultilineSignature(lambda)
            )
            || (exceeds && !context.FollowsNarrowLeftPart(arrow));
    }

    private static bool RequiresSeparatedBlock(
        AnonymousFunctionExpressionSyntax node,
        FormatContext context,
        SyntaxNodeOrToken firstHeader,
        BlockSyntax block,
        bool includeWidth
    ) =>
        context.SpansLines(
            context.FirstToken(firstHeader),
            node.GetLastToken()
        )
        || context.WillBeMultiline(block, includeWidth)
        || (
            includeWidth
            && context.IsMaxLineLengthExceeded(block.OpenBraceToken)
        );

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
                node is ParenthesizedLambdaExpressionSyntax {
                    ReturnType: { } type
                }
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
            && context.GetTrailingTrivia(opener)
                .All(
                    static trivia =>
                        trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                        || trivia.IsKind(SyntaxKind.EndOfLineTrivia)
                )
            && !context.IsMaxLineLengthExceeded(
                opener,
                context.Root,
                GetHeaderLineIndent(node, context, firstHeader, opener, indentCount),
                opener
            );
    }

    private static SyntaxNode GetName(LambdaExpressionSyntax lambda) =>
        lambda is ParenthesizedLambdaExpressionSyntax parenthesized
            ? parenthesized.ParameterList
            : ((SimpleLambdaExpressionSyntax)lambda).Parameter;

    private static
        (
            ParameterListSyntax? List,
            TypeSyntax? ReturnType,
            SyntaxToken JoinedOpener
        )
        GetSignature(
            AnonymousFunctionExpressionSyntax node
        ) =>
            node switch
            {
                ParenthesizedLambdaExpressionSyntax lambda =>
                    (
                        lambda.ParameterList,
                        lambda.ReturnType,
                        lambda.Modifiers.Count > 0
                        || lambda.ReturnType is not null
                            ? lambda.ParameterList.OpenParenToken
                            : default
                    ),

                AnonymousMethodExpressionSyntax {
                    ParameterList: { } list
                }
                    => (list, null, list.OpenParenToken),

                _ => (null, null, default)
            };
}

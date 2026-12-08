using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;

/// <summary>Boundary rules shared by owners with an operator, keyword or separator before an operand.</summary>
internal static class OperandLayout
{
    /// <summary>
    /// Places an operand its owner's Join stage could not join: a protected break keeps it on its own line one level
    /// beyond <paramref name="indentCount"/>.
    /// </summary>
    /// <example><c>! // keep</c> / <c>a</c> keeps <c>a</c> one level in.</example>
    internal static bool ReformatUnaryOperandBoundary(
        this FormatContext context,
        SyntaxNodeOrToken first,
        SyntaxNodeOrToken second,
        uint indentCount
    ) =>
        context.ReformatBoundary(
            first,
            second,
            BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
        );

    /// <summary>
    /// Predicts a node that is multiline only through protected separations of its unary boundary or through
    /// continuation-only parts, so its host may keep it on the current line.
    /// </summary>
    internal static bool WillBeContinuationOnlyMultiline(this FormatContext context, SyntaxNode node)
    {
        return node switch
        {
            DeclarationPatternSyntax pattern => Separated(pattern.Type, pattern.Designation),
            VarPatternSyntax pattern => Separated(pattern.VarKeyword, pattern.Designation),
            UnaryPatternSyntax pattern => Separated(pattern.OperatorToken, pattern.Pattern),
            RelationalPatternSyntax pattern => Separated(pattern.OperatorToken, pattern.Expression),
            ConstantPatternSyntax pattern => context.WillBeContinuationOnlyMultiline(pattern.Expression),
            PrefixUnaryExpressionSyntax expression => Separated(expression.OperatorToken, expression.Operand),
            CastExpressionSyntax expression => Separated(expression.CloseParenToken, expression.Expression),
            RefExpressionSyntax expression => Separated(expression.RefKeyword, expression.Expression),
            _ => false
        };

        bool Separated(SyntaxNodeOrToken first, SyntaxNodeOrToken second) =>
            (
                context.StaysSeparated(first, second)
                || IsContinuationOnly(first)
                || IsContinuationOnly(second)
            )
            && IsFlatOrContinuationOnly(first)
            && IsFlatOrContinuationOnly(second);

        bool IsContinuationOnly(SyntaxNodeOrToken part) =>
            part.AsNode() is { } child
            && context.WillBeMultiline(child)
            && context.WillBeContinuationOnlyMultiline(child);

        bool IsFlatOrContinuationOnly(SyntaxNodeOrToken part) =>
            part.AsNode() is not { } child
            || !context.WillBeMultiline(child)
            || context.WillBeContinuationOnlyMultiline(child);
    }

    /// <summary>Joins a whitespace-only break before a list opener with no separator: <c>M</c> / <c>()</c> → <c>M()</c>.</summary>
    internal static bool JoinListOpener(this FormatContext context, SyntaxNodeOrToken previous, SyntaxNode? list) =>
        list is not null
        && context.JoinWhitespaceOnly(previous, list, InlineSeparator.None);

    /// <summary>Joins whitespace-only breaks on both sides of a name separator such as <c>.</c> or <c>::</c>.</summary>
    internal static bool JoinSeparatorBoundaries(
        this FormatContext context,
        SyntaxNodeOrToken before,
        SyntaxToken separator,
        SyntaxNodeOrToken after
    )
    {
        bool beforeJoined = context.JoinWhitespaceOnly(before, separator, InlineSeparator.None);
        bool afterJoined = context.JoinWhitespaceOnly(separator, after, InlineSeparator.None);

        return beforeJoined || afterJoined;
    }

    /// <summary>Joins a whitespace-only break before a statement's terminating semicolon.</summary>
    internal static bool JoinTerminator(this FormatContext context, StatementSyntax statement)
    {
        SyntaxToken semicolon = statement.GetLastToken();

        return context.JoinWhitespaceOnly(
            context.PreviousToken(semicolon),
            semicolon,
            InlineSeparator.None
        );
    }

    /// <summary>
    /// Places a jump statement: an optional operand one level in when separated by protective trivia, and the
    /// terminator at the statement baseline when protective trivia keeps it on its own line.
    /// </summary>
    /// <example><c>goto</c> / <c>label;</c> keeps its authored break only with a comment; <c>break</c> / <c>;</c>
    /// becomes <c>break;</c>.</example>
    internal static bool ReformatJumpStatement(
        this FormatContext context,
        SyntaxToken keyword,
        SyntaxNode? operand,
        SyntaxToken semicolon,
        uint indentCount
    )
    {
        bool operandChanged = false;

        if (operand is not null)
        {
            operandChanged =
                context.ReformatBoundary(
                    keyword,
                    operand,
                    BoundaryLayout.Structural(
                        indentCount + 1,
                        breakRequired: context.RequiresLeadingLine(operand)
                    )
                );
        }

        SyntaxNodeOrToken last =
            operand is not null
                ? operand
                : keyword;

        bool terminatorChanged =
            context.ReformatBoundary(
                last,
                semicolon,
                BoundaryLayout.Structural(indentCount, breakRequired: false)
            );

        return operandChanged || terminatorChanged;
    }

    /// <summary>
    /// Tests whether an expression must start its own line so its leading sub-expression's closer or continuations
    /// do not collide with its own outer operators (a conditional expression with a multiline condition, or a binary
    /// expression whose leftmost operand is multiline).
    /// </summary>
    internal static bool RequiresLeadingLine(this FormatContext context, SyntaxNode? expression)
    {
        if (expression is ConditionalExpressionSyntax conditional)
        {
            return conditional.Condition is BinaryExpressionSyntax binaryCondition
                ? context.RequiresLeadingLine(binaryCondition)
                : context.WillBeMultiline(conditional.Condition, includeWidth: false);
        }

        if (expression is BinaryExpressionSyntax binary)
        {
            ExpressionSyntax leftmost = binary.Left;

            while (
                leftmost is BinaryExpressionSyntax nested
                && binary.IsUnitMember(nested)
            )
            {
                binary = nested;
                leftmost = binary.Left;
            }

            return context.WillBeMultiline(leftmost, includeWidth: false);
        }

        return false;
    }

    /// <summary>
    /// Reports whether a multiline expression may stay on a parenthesized header opener line (such as <c>if (</c>)
    /// without returning a closing delimiter to the header's own baseline.
    /// </summary>
    internal static bool CanAlignInParenthesizedHeader(this FormatContext context, SyntaxNode? expression)
    {
        if (expression is null
            || context.RequiresLeadingLine(expression)
        )
        {
            return false;
        }

        while (true)
        {
            switch (expression)
            {
                case BinaryExpressionSyntax:
                case ConditionalExpressionSyntax:
                    return true;

                case IsPatternExpressionSyntax isPattern:
                    return !context.WillBeMultiline(isPattern.Expression)
                        && IsPatternExpressionFormatter.WillMoveIsKeyword(isPattern, context, includeWidth: true);

                case InvocationExpressionSyntax:
                case ElementAccessExpressionSyntax:
                case MemberAccessExpressionSyntax:
                case ConditionalAccessExpressionSyntax:
                    return context.GetAccessChain((ExpressionSyntax)expression)
                        .CanAlignInParenthesizedHeader(includeWidth: true);

                case PrefixUnaryExpressionSyntax unary:
                    expression = unary.Operand;
                    continue;

                case AwaitExpressionSyntax awaitExpression:
                    expression = awaitExpression.Expression;
                    continue;

                case CastExpressionSyntax cast:
                    expression = cast.Expression;
                    continue;

                default:
                    return false;
            }
        }
    }

    /// <summary>
    /// Places a header break its owner's Join stage could not join: a protected break keeps its line and takes
    /// <paramref name="indentCount"/>.
    /// </summary>
    internal static bool PlaceHeaderBoundary(
        this FormatContext context,
        SyntaxNodeOrToken previous,
        SyntaxNodeOrToken following,
        uint indentCount,
        uint? commentIndentCount = null
    )
    {
        if (context.OnSameLine(previous, context.FirstToken(following)))
        {
            return false;
        }

        return context.ReformatBoundary(
            previous,
            following,
            BoundaryLayout.Structural(indentCount, breakRequired: false)
                .WithCommentIndent(commentIndentCount ?? indentCount)
        );
    }
}

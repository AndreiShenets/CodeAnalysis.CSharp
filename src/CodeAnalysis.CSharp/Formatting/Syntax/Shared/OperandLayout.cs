using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;

/// <summary>Boundary rules shared by owners with an operator, keyword or separator before an operand.</summary>
internal static class OperandLayout
{
    /// <summary>
    /// Joins a whitespace-only break between an operator and its operand with <paramref name="separator"/>; a
    /// protected break keeps the operand on its own line one level beyond <paramref name="indentCount"/>.
    /// </summary>
    /// <example><c>!</c> / <c>a</c> becomes <c>!a</c>; <c>! // keep</c> / <c>a</c> keeps <c>a</c> one level in.
    /// </example>
    internal static bool ReformatUnaryOperandBoundary(
        this FormatContext context,
        SyntaxNodeOrToken first,
        SyntaxNodeOrToken second,
        InlineSeparator separator,
        uint indentCount
    )
    {
        bool joined = context.JoinWhitespaceOnly(first, second, separator);

        bool separated =
            context.ReformatBoundary(
                first,
                second,
                BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
            );

        return joined || separated;
    }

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
        list is not null && context.JoinWhitespaceOnly(previous, list, InlineSeparator.None);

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

        return context.JoinWhitespaceOnly(context.PreviousToken(semicolon), semicolon, InlineSeparator.None);
    }

    /// <summary>
    /// Places a jump statement: an optional operand one level in when separated by protective trivia, and the
    /// terminator at the statement baseline when protective trivia keeps it on its own line.
    /// </summary>
    /// <example><c>goto</c> / <c>label;</c> keeps its authored break only with a comment; <c>break</c> / <c>;</c>
    /// becomes <c>break;</c>.</example>
    internal static bool ReformatJumpStatement(
        this FormatContext context,
        StatementSyntax statement,
        SyntaxToken keyword,
        SyntaxNode? operand,
        SyntaxToken semicolon,
        uint indentCount
    )
    {
        bool joined = context.JoinTerminator(statement);
        bool operandChanged = false;

        if (operand is not null)
        {
            operandChanged =
                context.ReformatBoundary(
                    keyword,
                    operand,
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false)
                );
        }

        SyntaxNodeOrToken last =
            operand is not null
                ? operand
                : keyword;

        bool terminatorChanged =
            context.ReformatBoundary(last, semicolon, BoundaryLayout.Structural(indentCount, breakRequired: false));

        return joined || operandChanged || terminatorChanged;
    }

    /// <summary>
    /// Joins a whitespace-only header break with <paramref name="separator"/>; a protected break keeps its line and
    /// takes <paramref name="indentCount"/>.
    /// </summary>
    internal static bool ReformatHeaderBoundary(
        this FormatContext context,
        SyntaxNodeOrToken previous,
        SyntaxNodeOrToken following,
        InlineSeparator separator,
        uint indentCount,
        uint? commentIndentCount = null
    )
    {
        if (context.JoinWhitespaceOnly(previous, following, separator))
        {
            return true;
        }

        if (context.OnSameLine(previous, FormatContext.FirstToken(following)))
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

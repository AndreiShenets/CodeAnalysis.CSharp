using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

/// <summary>
/// Places and inspects the operand that follows a query-clause keyword, shared by the query clauses.
/// </summary>
internal static class QueryOperandExtensions
{
    extension<TClause>(TClause node) where TClause : SyntaxNode
    {
        /// <summary>
        /// Tests whether the operand after a clause keyword will be multiline without its width steps, or will be
        /// after its own formatting while the keyword's line fits. A break the operand's owner will join does not
        /// count. On an overlong line the operand's prediction may only reflect that width, which
        /// moving the keyword's part resolves first; a still-multiline operand is seen when the clause reconciles.
        /// </summary>
        /// <example>With max_line_length = 38 at baseline 3, for <c>by item % 100000</c> in
        /// <c>group item by item % 100000;</c> (40 characters): false, although the binary would chop at its current
        /// position. For <c>in @"first</c> above <c>second"</c>: true.</example>
        internal bool IsOperandMultiline(
            SyntaxToken keyword,
            ExpressionSyntax operand,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            operand.WillBeMultiline(
                options.WithoutLineLimit(),
                indentationWalker,
                cancellationToken
            )
            || (
                !node.IsKeywordLineExceeded(keyword, operand, options, indentationWalker, cancellationToken)
                && operand.WillBeMultiline(options, indentationWalker, cancellationToken)
            );

        /// <summary>
        /// Tests whether the keyword's line exceeds the maximum width, measured as joined when the operand spans
        /// lines only through breaks its owners will join. Read-only; call on the original clause.
        /// </summary>
        /// <example>With max_line_length = 28 at baseline 3:
        /// <code>
        /// where !
        ///     F(x + 1, x + 2)   // true: the joined line "where !F(x + 1, x + 2)" is 30 columns
        /// where x > 0           // false
        /// </code></example>
        private bool IsKeywordLineExceeded(
            SyntaxToken keyword,
            ExpressionSyntax operand,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            operand.WillJoinToOneLine(options, indentationWalker, cancellationToken)
                ? indentationWalker.IsJoinedMaxLineLengthExceeded(node, node, keyword, operand.GetLastToken(), options)
                : indentationWalker.IsMaxLineLengthExceeded(node, node, keyword, options);

        /// <summary>
        /// Places the operand after a clause keyword one level past the keyword's line. A multiline operand, or an
        /// overlong keyword line, starts its own line there; a separated operand keeps its line and loses
        /// structural gaps; an inline operand otherwise stays. The operand's interior stays with its owner.
        /// </summary>
        /// <example>At default options, with the clause at baseline 3:
        /// <code>
        /// // Before:
        /// select @"first
        /// second"
        /// where
        ///
        ///             item > 0
        /// // After:
        /// select
        ///     @"first
        /// second"
        /// where
        ///     item > 0
        /// </code>
        /// <c>select item</c> is unchanged at default width.
        /// </example>
        internal (TClause Node, bool Changed) PlaceKeywordOperand(
            SyntaxToken keyword,
            ExpressionSyntax operand,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool breakRequired =
                operand.WillBeMultiline(options, indentationWalker, cancellationToken)
                || node.IsKeywordLineExceeded(keyword, operand, options, indentationWalker, cancellationToken);

            return node.ReformatBoundaries(
                [keyword, operand],
                BoundaryLayout.Structural(indentationWalker.GetIndentCount(node) + 1, breakRequired),
                options,
                newLine,
                cancellationToken
            );
        }
    }
}

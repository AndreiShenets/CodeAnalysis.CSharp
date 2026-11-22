using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class RefValueExpressionSyntaxExtensions
{
    extension(RefValueExpressionSyntax node)
    {
        /// <summary>
        /// Formats <c>__refvalue(</c> keyword-operand parentheses through the shared layout: a whitespace-only keyword break
        /// joins with no separator, and multiline contents start their own lines at baseline + 1 with <c>)</c> at
        /// baseline. The containing owner places <c>__refvalue</c>; the expression and type keep their interiors.
        /// </summary>
        /// <example>At baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         __refvalue(r, int
        ///             )
        /// // After:
        ///         __refvalue(
        ///             r,
        ///             int
        ///         )
        /// // Before and after (unchanged):
        ///         __refvalue(r, int)
        /// </code></example>
        internal (RefValueExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatKeywordOperandParentheses(
                node.Keyword,
                node.OpenParenToken,
                [node.Expression, node.Comma, node.Type],
                node.CloseParenToken,
                options,
                indentationWalker,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Predicts whether this expression will be multiline after formatting; see the shared keyword-operand
        /// prediction. Read-only.
        /// </summary>
        /// <example><c>__refvalue(r, int)</c>: false. <c>__refvalue(r, int</c> / <c>)</c>: true.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.KeywordOperandParenthesesWillBeMultiline(
                node.Keyword,
                node.OpenParenToken,
                [node.Expression, node.Comma, node.Type],
                node.CloseParenToken,
                options,
                indentationWalker,
                cancellationToken
            );
    }

    extension(RefValueExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this ref value expression's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// __refvalue ( r ,  int )
        /// // After:
        /// __refvalue(r, int)
        /// ]]></code></example>
        internal (RefValueExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this ref value expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Keyword) => InlineSeparator.None,
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.Is(node.Expression) => InlineSeparator.None,
                _ when left.Is(node.Comma) => InlineSeparator.Space,
                _ when left.Is(node.Type) => InlineSeparator.None,
                _ => null
            };
    }
}

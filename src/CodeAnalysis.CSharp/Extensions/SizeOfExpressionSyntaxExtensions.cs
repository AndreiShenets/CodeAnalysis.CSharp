using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SizeOfExpressionSyntaxExtensions
{
    extension(SizeOfExpressionSyntax node)
    {
        /// <summary>
        /// Formats <c>sizeof(</c> keyword-operand parentheses through the shared layout: a whitespace-only keyword break
        /// joins with no separator, and multiline contents start their own line at baseline + 1 with <c>)</c> at
        /// baseline. The containing owner places <c>sizeof</c>; the type keeps its interior.
        /// </summary>
        /// <example>At baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         sizeof(int
        ///             )
        /// // After:
        ///         sizeof(
        ///             int
        ///         )
        /// // Before and after (unchanged):
        ///         sizeof(int)
        /// </code></example>
        internal (SizeOfExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatKeywordOperandParentheses(
                node.Keyword,
                node.OpenParenToken,
                [node.Type],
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
        /// <example><c>sizeof(int)</c>: false. <c>sizeof(int</c> / <c>)</c>: true.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.KeywordOperandParenthesesWillBeMultiline(
                node.Keyword,
                node.OpenParenToken,
                [node.Type],
                node.CloseParenToken,
                options,
                indentationWalker,
                cancellationToken
            );
    }

    extension(SizeOfExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this size of expression's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// sizeof ( int )
        /// // After:
        /// sizeof(int)
        /// ]]></code></example>
        internal (SizeOfExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this size of expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Keyword) => InlineSeparator.None,
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.Is(node.Type) => InlineSeparator.None,
                _ => null
            };
    }
}

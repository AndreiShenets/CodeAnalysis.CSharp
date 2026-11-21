using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class DefaultExpressionSyntaxExtensions
{
    extension(DefaultExpressionSyntax node)
    {
        /// <summary>
        /// Formats <c>default(</c> keyword-operand parentheses through the shared layout: a whitespace-only keyword break
        /// joins with no separator, and multiline contents start their own line at baseline + 1 with <c>)</c> at
        /// baseline. The containing owner places <c>default</c>; the type keeps its interior.
        /// </summary>
        /// <example>At baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         default(int
        ///             )
        /// // After:
        ///         default(
        ///             int
        ///         )
        /// // Before and after (unchanged):
        ///         default(int)
        /// </code></example>
        internal (DefaultExpressionSyntax Node, bool Changed) ReformatLayout(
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
        /// <example><c>default(int)</c>: false. <c>default(int</c> / <c>)</c>: true.</example>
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
}

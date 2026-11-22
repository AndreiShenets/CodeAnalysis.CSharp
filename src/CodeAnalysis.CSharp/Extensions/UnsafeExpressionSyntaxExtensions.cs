#pragma warning disable RSEXPERIMENTAL006 // UnsafeExpressionSyntax is a preview Roslyn API.

using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class UnsafeExpressionSyntaxExtensions
{
    extension(UnsafeExpressionSyntax node)
    {
        /// <summary>
        /// Formats <c>unsafe (</c> keyword-operand parentheses through the shared layout: a whitespace-only keyword
        /// break joins with one space, as the inline gap requires, and multiline contents start their own line at
        /// baseline + 1 with <c>)</c> at baseline. The containing owner places <c>unsafe</c>; the expression keeps its
        /// interior.
        /// </summary>
        /// <example>At baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         unsafe (*p
        ///             )
        /// // After:
        ///         unsafe (
        ///             *p
        ///         )
        /// // Before and after (unchanged):
        ///         unsafe (*p)
        /// </code></example>
        internal (UnsafeExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatKeywordOperandParentheses(
                node.Keyword,
                node.OpenParenToken,
                [node.Expression],
                node.CloseParenToken,
                options,
                indentationWalker,
                newLine,
                cancellationToken,
                keywordSeparator: SyntaxFactory.TriviaList(SyntaxFactory.Space)
            );

        /// <summary>
        /// Predicts whether this expression will be multiline after formatting; see the shared keyword-operand
        /// prediction. Read-only.
        /// </summary>
        /// <example><c>unsafe (*p)</c>: false. <c>unsafe (*p</c> / <c>)</c>: true.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.KeywordOperandParenthesesWillBeMultiline(
                node.Keyword,
                node.OpenParenToken,
                [node.Expression],
                node.CloseParenToken,
                options,
                indentationWalker,
                cancellationToken
            );
    }

    extension(UnsafeExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this unsafe expression's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// unsafe  ( *p )
        /// // After:
        /// unsafe (*p)
        /// ]]></code></example>
        internal (UnsafeExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this unsafe expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Keyword) => InlineSeparator.Space,
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.Is(node.Expression) => InlineSeparator.None,
                _ => null
            };
    }
}

using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ParenthesizedExpressionSyntaxExtensions
{
    extension(ParenthesizedExpressionSyntax node)
    {
        /// <summary>
        /// Gives multiline parentheses their canonical shape: the expression starts its own line at the
        /// parentheses' baseline + 1 and <c>)</c> starts its own line at the baseline. Applies when the
        /// expression is or will be multiline, or an authored break separates either parenthesis; removes
        /// structural gaps there, and standalone comments before <c>)</c> use baseline + 1. Compact parentheses
        /// stay unchanged; no width-driven break is selected. The containing owner places <c>(</c>; the
        /// expression keeps its interior, including binary operators.
        /// </summary>
        /// <example>At baseline 2 with default options:
        /// <code>
        /// // Before:
        ///         return (isA || isB || isC || isD);
        /// // After (the binary then chops through its own visit):
        ///         return (
        ///             isA
        ///             || isB
        ///             || isC
        ///             || isD
        ///         );
        /// // Before and after (unchanged):
        ///         return (isA || isB) &amp;&amp; isC;
        /// </code></example>
        internal (ParenthesizedExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (!node.WillBeMultiline(options, indentationWalker, cancellationToken))
            {
                return (node, false);
            }

            uint indentCount = indentationWalker.GetIndentCount(node);

            (ParenthesizedExpressionSyntax result, bool expressionChanged) =
                node.ReformatBoundaries(
                    [node.OpenParenToken, node.Expression],
                    BoundaryLayout.Attached(indentCount + 1, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool closerChanged) =
                result.ReformatBoundaries(
                    [result.Expression, result.CloseParenToken],
                    BoundaryLayout.Attached(indentCount, breakRequired: true)
                        .WithCommentIndent(indentCount + 1),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, expressionChanged || closerChanged);
        }

        /// <summary>
        /// Predicts whether these parentheses will be multiline after formatting: a break remains at their own
        /// boundaries, or their expression will be multiline through its own formatting. A break inside the
        /// expression that its owner will join does not count.
        /// </summary>
        /// <example>
        /// <c>(isA || isB)</c> at default width: false. <c>(isA || isB || isC || isD)</c>: true, the binary
        /// chops.
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            !node.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                node.Expression.GetFirstToken().Span,
                node.SyntaxTree,
                cancellationToken
            )
            || !node.Expression.GetLastToken().Span.ConnectsOnTheSameLineWith(
                node.CloseParenToken.Span,
                node.SyntaxTree,
                cancellationToken
            )
            || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(ParenthesizedExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this parenthesized expression's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// ( o )
        /// // After:
        /// (o)
        /// ]]></code></example>
        internal (ParenthesizedExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this parenthesized expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.Is(node.Expression) => InlineSeparator.None,
                _ => null
            };
    }
}

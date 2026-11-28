using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ParenthesizedPatternSyntaxExtensions
{
    extension(ParenthesizedPatternSyntax node)
    {
        /// <summary>
        /// Gives multiline pattern parentheses their canonical shape: the pattern starts its own line at the
        /// parentheses' baseline + 1 and <c>)</c> starts its own line at the baseline. Applies when the pattern is
        /// or will be multiline, or an authored break separates either parenthesis; removes structural gaps there,
        /// and standalone comments before <c>)</c> use baseline + 1. Compact parentheses stay unchanged; no
        /// width-driven break is selected. The containing owner places <c>(</c>; the pattern keeps its interior.
        /// </summary>
        /// <example>At baseline 3 with default options:
        /// <code>
        /// // Before:
        ///             not (&gt; 0 and &lt; 10 and not 3 and not 7)
        /// // After (the binary pattern then chops through its own visit):
        ///             not (
        ///                 &gt; 0
        ///                 and &lt; 10
        ///                 and not 3
        ///                 and not 7
        ///             )
        /// // Before and after (unchanged):
        ///             not (&gt; 0 and &lt; 10)
        /// </code></example>
        internal (ParenthesizedPatternSyntax Node, bool Changed) ReformatLayout(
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

            (ParenthesizedPatternSyntax result, bool patternChanged) =
                node.ReformatBoundaries(
                    [node.OpenParenToken, node.Pattern],
                    BoundaryLayout.Attached(indentCount + 1, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool closerChanged) =
                result.ReformatBoundaries(
                    [result.Pattern, result.CloseParenToken],
                    BoundaryLayout.Attached(indentCount, breakRequired: true)
                        .WithCommentIndent(indentCount + 1),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, patternChanged || closerChanged);
        }

        /// <summary>
        /// Predicts whether these parentheses will be multiline after formatting: they are multiline now, or their
        /// pattern will be multiline through its own formatting.
        /// </summary>
        /// <example>
        /// <c>(&gt; 0 and &lt; 10)</c> at default width: false. <c>(&gt; 0 and &lt; 10 and not 3 and not 7)</c>: true,
        /// the binary pattern chops.
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.Pattern.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(ParenthesizedPatternSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this parenthesized pattern's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// ( < 1 )
        /// // After:
        /// (< 1)
        /// ]]></code></example>
        internal (ParenthesizedPatternSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this parenthesized pattern's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.Is(node.Pattern) => InlineSeparator.None,
                _ => null
            };
    }
}

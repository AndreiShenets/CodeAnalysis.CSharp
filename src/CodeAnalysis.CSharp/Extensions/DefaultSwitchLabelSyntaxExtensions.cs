using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class DefaultSwitchLabelSyntaxExtensions
{
    extension(DefaultSwitchLabelSyntax node)
    {
        /// <summary>
        /// Joins a whitespace-only break between <c>default</c> and <c>:</c> with no separator. Protective trivia
        /// keeps <c>:</c> on its own line at the label baseline; gaps are removed and inline spacing is preserved.
        /// </summary>
        /// <remarks>The containing section places the label start.</remarks>
        /// <example>With label level 3 and default options:
        /// <code>
        /// // Before:
        ///             default
        ///
        ///                     :
        /// // After (Changed = true):
        ///             default:
        /// // Before:
        ///             default // keep
        ///                     :
        /// // After (Changed = true):
        ///             default // keep
        ///             :
        /// </code>
        /// <c>default  :</c> is unchanged.
        /// </example>
        internal (DefaultSwitchLabelSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                node.Keyword.JoinWhitespaceOnlyBoundary(node.ColonToken, default, cancellationToken);

            DefaultSwitchLabelSyntax result =
                joined
                    ? node.ReplaceTokens(
                        [node.Keyword, node.ColonToken],
                        (original, _) =>
                            original == node.Keyword
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    )
                    : node;

            (result, bool colonChanged) =
                result.ReformatBoundaries(
                    [result.Keyword, result.ColonToken],
                    BoundaryLayout.Structural(indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, joined || colonChanged);
        }
    }

    extension(DefaultSwitchLabelSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this default switch label's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// default :
        /// // After:
        /// default:
        /// ]]></code></example>
        internal (DefaultSwitchLabelSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this default switch label's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Keyword) => InlineSeparator.None,
                _ => null
            };
    }
}

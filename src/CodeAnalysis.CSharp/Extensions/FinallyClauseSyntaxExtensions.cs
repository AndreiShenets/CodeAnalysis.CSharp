using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class FinallyClauseSyntaxExtensions
{
    extension(FinallyClauseSyntax node)
    {
        /// <summary>
        /// Starts the finally block on its own line at the clause baseline, removing blank lines before it.
        /// </summary>
        /// <remarks>
        /// The containing try statement places the clause start; the block interior remains unchanged.
        /// </remarks>
        /// <example>With clause level 2:
        /// <code>
        /// // Before:
        ///         finally { }
        /// // After (Changed = true):
        ///         finally
        ///         { }
        /// </code>
        /// </example>
        internal (FinallyClauseSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.FinallyKeyword, node.Block],
                BoundaryLayout.Structural(indentationWalker.GetIndentCount(node), breakRequired: true),
                options,
                newLine,
                cancellationToken
            );
    }

    extension(FinallyClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this finally clause's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// finally  { }
        /// // After:
        /// finally { }
        /// ]]></code></example>
        internal (FinallyClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this finally clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.FinallyKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}

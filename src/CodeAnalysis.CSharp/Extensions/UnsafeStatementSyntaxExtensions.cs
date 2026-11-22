using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class UnsafeStatementSyntaxExtensions
{
    extension(UnsafeStatementSyntax node)
    {
        /// <summary>
        /// Starts the unsafe block on its own line at the statement baseline, even when compact, removing blank
        /// lines before it. A standalone comment before the block uses the same baseline.
        /// </summary>
        /// <remarks>
        /// The containing owner places the statement start; the block interior remains unchanged.
        /// </remarks>
        /// <example>With statement level 2:
        /// <code>
        /// // Before:
        ///         unsafe { }
        /// // After (Changed = true):
        ///         unsafe
        ///         { }
        /// </code>
        /// </example>
        internal (UnsafeStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.UnsafeKeyword, node.Block],
                BoundaryLayout.Structural(indentationWalker.GetIndentCount(node), breakRequired: true),
                options,
                newLine,
                cancellationToken
            );
    }

    extension(UnsafeStatementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this unsafe statement's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// unsafe  { }
        /// // After:
        /// unsafe { }
        /// ]]></code></example>
        internal (UnsafeStatementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this unsafe statement's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.UnsafeKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}

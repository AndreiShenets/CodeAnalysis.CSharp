using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class CheckedStatementSyntaxExtensions
{
    extension(CheckedStatementSyntax node)
    {
        /// <summary>
        /// Starts the checked or unchecked block on its own line at the statement baseline, even when compact,
        /// removing blank lines before it. A standalone comment before the block uses the same baseline.
        /// </summary>
        /// <remarks>
        /// The containing owner places the statement start; the block interior remains unchanged.
        /// </remarks>
        /// <example>With statement level 2:
        /// <code>
        /// // Before:
        ///         unchecked { }
        /// // After (Changed = true):
        ///         unchecked
        ///         { }
        /// </code>
        /// </example>
        internal (CheckedStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.Keyword, node.Block],
                BoundaryLayout.Structural(indentationWalker.GetIndentCount(node), breakRequired: true),
                options,
                newLine,
                cancellationToken
            );
    }
}

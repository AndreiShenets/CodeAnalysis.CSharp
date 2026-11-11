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
}

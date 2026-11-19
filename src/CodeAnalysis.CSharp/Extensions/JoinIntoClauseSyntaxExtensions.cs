using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class JoinIntoClauseSyntaxExtensions
{
    extension(JoinIntoClauseSyntax node)
    {
        /// <summary>
        /// Places an identifier separated from <c>into</c> one level past the <c>into</c> line, without structural
        /// gaps. An inline identifier stays; the <c>into</c> start belongs to the join.
        /// </summary>
        /// <example>With the join at baseline 3:
        /// <code>
        /// // Before:
        /// into
        ///
        /// matches
        /// // After:
        /// into
        ///     matches
        /// </code></example>
        internal (JoinIntoClauseSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.IntoKeyword, node.Identifier],
                BoundaryLayout.Structural(indentationWalker.GetIndentCount(node) + 1, breakRequired: false),
                options,
                newLine,
                cancellationToken
            );
    }
}

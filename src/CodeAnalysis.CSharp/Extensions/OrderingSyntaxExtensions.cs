using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class OrderingSyntaxExtensions
{
    extension(OrderingSyntax node)
    {
        /// <summary>
        /// Places a direction keyword separated from its expression one level past the ordering's baseline, without
        /// structural gaps. An inline or absent direction is unchanged.
        /// </summary>
        /// <example>With the ordering inline after <c>orderby</c> at baseline 3:
        /// <code>
        /// // Before:
        /// orderby item
        ///
        /// descending
        /// // After:
        /// orderby item
        ///     descending
        /// </code></example>
        internal (OrderingSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.AscendingOrDescendingKeyword.RawKind == 0
                ? (node, false)
                : node.ReformatBoundaries(
                    [node.Expression, node.AscendingOrDescendingKeyword],
                    BoundaryLayout.Structural(indentationWalker.GetIndentCount(node) + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );
    }
}

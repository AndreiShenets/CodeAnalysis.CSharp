using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class QueryContinuationSyntaxExtensions
{
    extension(QueryContinuationSyntax node)
    {
        /// <summary>
        /// Starts the continued body on its own line at the continuation's clause baseline, and places an identifier
        /// separated from <c>into</c> one level past the <c>into</c> line. The <c>into</c> start belongs to the
        /// enclosing body; the continued body places its own clauses.
        /// </summary>
        /// <example>At default options, with the continuation at baseline 3:
        /// <code>
        /// // Before:
        /// group item by item
        /// into
        ///
        ///             g select g;
        /// // After:
        /// group item by item
        /// into
        ///     g
        /// select g;
        /// </code></example>
        internal (QueryContinuationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            (QueryContinuationSyntax result, bool identifierChanged) =
                node.ReformatBoundaries(
                    [node.IntoKeyword, node.Identifier],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool bodyChanged) =
                result.ReformatBoundaries(
                    [result.Identifier, result.Body],
                    BoundaryLayout.Structural(indentCount, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, identifierChanged || bodyChanged);
        }
    }

    extension(QueryContinuationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this query continuation's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// into  g  select g
        /// // After:
        /// into g select g
        /// ]]></code></example>
        internal (QueryContinuationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this query continuation's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.IntoKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Identifier) => InlineSeparator.Space,
                _ => null
            };
    }
}

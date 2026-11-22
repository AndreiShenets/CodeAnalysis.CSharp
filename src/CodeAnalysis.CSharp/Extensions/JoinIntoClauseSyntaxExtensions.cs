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

    extension(JoinIntoClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this join into clause's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// into  pairs
        /// // After:
        /// into pairs
        /// ]]></code></example>
        internal (JoinIntoClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this join into clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.IntoKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}

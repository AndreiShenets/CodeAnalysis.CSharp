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
        /// Places a direction keyword one level past the ordering's baseline, without structural gaps. An inline
        /// direction moves to its own line when the ordering's line is overlong; it otherwise stays. An absent
        /// direction has nothing to place.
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
        /// </code>
        /// With max_line_length = 40, <c>customer.LastVisitDate descending</c> at 16 spaces (49 characters) becomes
        /// <c>customer.LastVisitDate</c> above <c>descending</c> one level in.
        /// </example>
        internal (OrderingSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken direction = node.AscendingOrDescendingKeyword;

            if (direction.RawKind == 0)
            {
                return (node, false);
            }

            bool breakRequired =
                indentationWalker.IsMaxLineLengthExceeded(node, node, direction, options);

            return node.ReformatBoundaries(
                [node.Expression, direction],
                BoundaryLayout.Structural(indentationWalker.GetIndentCount(node) + 1, breakRequired),
                options,
                newLine,
                cancellationToken
            );
        }
    }

    extension(OrderingSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this ordering's own parts to the separators of Roslyn's default C# formatter.
        /// Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// item  ascending
        /// // After:
        /// item ascending
        /// ]]></code></example>
        internal (OrderingSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this ordering's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Expression) => InlineSeparator.Space,
                _ => null
            };
    }
}

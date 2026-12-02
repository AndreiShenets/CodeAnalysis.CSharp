using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class TupleElementSyntaxExtensions
{
    extension(TupleElementSyntax node)
    {
        /// <summary>
        /// Formats the element's only owned boundary, between its type and optional name, at element baseline B.
        /// An authored break keeps the name on its own line at B + 1 with gaps removed; inline spacing stays. A type
        /// that will be multiline always separates the name. A still-overlong leading element then moves its name to
        /// B + 1 unless the type is not wider than one indentation level. The tuple places the element start; the
        /// type interior stays with its owner.
        /// </summary>
        /// <example>At element level 2 and max_line_length = 48:
        /// <code><![CDATA[
        /// // Before:
        ///         int
        ///
        ///         First,
        ///         System.Tuple<
        ///             int
        ///         > Second,
        ///         System.Threading.CancellationToken Token,
        /// // After:
        ///         int
        ///             First,
        ///         System.Tuple<
        ///             int
        ///         >
        ///             Second,
        ///         System.Threading.CancellationToken
        ///             Token,
        /// // Before and after (unchanged):
        ///         int  Count
        /// ]]></code></example>
        internal (TupleElementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.Identifier.IsKind(SyntaxKind.None))
            {
                return (node, false);
            }

            // An element's level comes from the code leading its tuple opener's line, which a detached tuple cannot
            // see, so the element resolves in context.
            uint continuationIndentCount = indentationWalker.GetIndentCount(indentationWalker.GetInContext(node)) + 1;
            bool typeMultiline = node.Type.WillBeMultiline(options, indentationWalker, cancellationToken);

            // A type whose only breaks its owners will join is measured on its joined line.
            bool typeJoins = node.Type.WillJoinToOneLine(options, indentationWalker, cancellationToken);

            (TupleElementSyntax result, bool changed) =
                node.ReformatBoundaries(
                    [node.Type, node.Identifier],
                    BoundaryLayout.Attached(continuationIndentCount, breakRequired: typeMultiline),
                    options,
                    newLine,
                    cancellationToken
                );

            if (!indentationWalker.IsLeading(node))
            {
                return (result, changed);
            }

            (result, bool moved) =
                result.ReformatEntryPartsForWidth(
                    node,
                    static element => [element.Type, element.Identifier],
                    continuationIndentCount,
                    indentationWalker,
                    options,
                    newLine,
                    cancellationToken,
                    element => typeJoins ? element.Type : null
                );

            return (result, changed || moved);
        }

        /// <summary>
        /// Predicts whether this element will be multiline after its own formatting: a break remains between its
        /// type and name, or the type will be multiline. Read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// int First            // false
        /// int
        ///     First            // true: the authored break stays
        /// int
        ///     [] Values        // false: the type's rank break joins
        /// </code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken);
    }

    extension(TupleElementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this tuple element's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// long  A
        /// // After:
        /// long A
        /// ]]></code></example>
        internal (TupleElementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this tuple element's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Type) => InlineSeparator.Space,
                _ => null
            };
    }
}

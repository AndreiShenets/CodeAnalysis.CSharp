using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class FromClauseSyntaxExtensions
{
    extension(FromClauseSyntax node)
    {
        /// <summary>
        /// Places this clause's parts. Separated parts keep their authored line at the clause baseline + 1, and
        /// structural gaps between them go. The <c>in</c> part moves to its own line when its source will be
        /// multiline or the <c>from</c> line is overlong; a multiline source, or one whose moved <c>in</c> line is
        /// still overlong, then starts below <c>in</c>, one level past the <c>in</c> line. Breaks are never joined; the source's interior stays with its owner.
        /// </summary>
        /// <example>At default options, with the clause at baseline 3:
        /// <code>
        /// // Before:
        /// from character in @"first
        /// second"
        /// // After:
        /// from character
        ///     in
        ///         @"first
        /// second"
        /// </code>
        /// <c>from item</c> above <c>in items</c> one level in is unchanged.
        /// </example>
        internal (FromClauseSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            bool sourceMultiline =
                node.IsOperandMultiline(
                    node.InKeyword,
                    node.Expression,
                    options,
                    indentationWalker,
                    cancellationToken
                );

            (FromClauseSyntax result, bool headChanged) =
                node.ReformatBoundaries(
                    node.Type is { } type
                        ? [node.FromKeyword, type, node.Identifier]
                        : [node.FromKeyword, node.Identifier],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool inChanged) =
                result.PlaceInPart(
                    node,
                    sourceMultiline,
                    indentCount + 1,
                    options,
                    indentationWalker,
                    newLine,
                    cancellationToken
                );

            bool inLeading = result.InKeyword.IsLeading(cancellationToken);

            uint sourceIndentCount =
                inLeading
                    ? indentCount + 2
                    : indentCount + 1;

            // An in that has just moved to its own line can still leave an overlong line; the source then starts
            // its own line below it in the same pass.
            bool sourceBreaks =
                sourceMultiline
                || (
                    inChanged
                    && inLeading
                    && indentationWalker.IsMaxLineLengthExceeded(node, result, result.InKeyword, options)
                );

            (result, bool sourceChanged) =
                result.ReformatBoundaries(
                    [result.InKeyword, result.Expression],
                    BoundaryLayout.Structural(sourceIndentCount, sourceBreaks),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, headChanged || inChanged || sourceChanged);
        }

        /// <summary>
        /// Predicts whether this clause will be multiline after formatting: it is multiline now or its source will
        /// be.
        /// </summary>
        /// <example><c>from item in items</c>: false. <c>from item in new[] { 1 }</c> with an expanding array:
        /// true.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken);

        /// <summary>
        /// Places the <c>in</c> part at <paramref name="inIndentCount"/>, starting its own line when its source is
        /// multiline or the <c>from</c> line of the original clause, with <c>in</c> kept inline, is overlong.
        /// An inline <c>in</c> otherwise stays.
        /// </summary>
        /// <example>With max_line_length = 39 at baseline 3:
        /// <c>from element in pendingItems</c> (40 characters) becomes <c>from element</c> above
        /// <c>in pendingItems</c> one level in.</example>
        private (FromClauseSyntax Node, bool Changed) PlaceInPart(
            FromClauseSyntax original,
            bool sourceMultiline,
            uint inIndentCount,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool breakRequired =
                sourceMultiline
                || indentationWalker.IsMaxLineLengthExceeded(original, node, options);

            return node.ReformatBoundaries(
                [node.Identifier, node.InKeyword],
                BoundaryLayout.Structural(inIndentCount, breakRequired),
                options,
                newLine,
                cancellationToken
            );
        }
    }

    extension(FromClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this from clause's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// from  int  other  in  items
        /// // After:
        /// from int other in items
        /// ]]></code></example>
        internal (FromClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this from clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.FromKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Identifier) => InlineSeparator.Space,
                _ when left.Is(node.InKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Type) => InlineSeparator.Space,
                _ => null
            };
    }
}

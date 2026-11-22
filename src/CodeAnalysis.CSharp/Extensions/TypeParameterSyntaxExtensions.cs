using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class TypeParameterSyntaxExtensions
{
    extension(TypeParameterSyntax node)
    {
        /// <summary>
        /// Formats the entry's attribute exterior and variance/identifier boundary at the list-established entry
        /// baseline. A separated identifier keeps its authored break at baseline + 1 without gaps; variance is never
        /// joined. The whole attribute sequence splits at the baseline when physically multiline, when the remainder
        /// is multiline, or when the entry starts its line and that line exceeds the width. Unlike declaration hosts,
        /// the entry keeps no blank-line grouping between its lists or before the following token.
        /// The containing list owns the entry start and separators; attribute-list interiors stay child-owned.
        /// </summary>
        /// <example>At entry baseline 1 with default options:
        /// <code><![CDATA[
        /// // Before:
        /// interface I<
        ///     out
        /// T,
        ///     [A] in
        ///
        ///             U
        /// > { }
        /// // After:
        /// interface I<
        ///     out
        ///         T,
        ///     [A]
        ///     in
        ///         U
        /// > { }
        /// ]]></code>
        /// An inline entry such as <c>record R&lt;[A] T&gt;(int First, int Second);</c> does not start its line, so
        /// following parameter-list width never splits its attributes.</example>
        internal (TypeParameterSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            (TypeParameterSyntax result, bool changed) =
                node.ReformatVarianceBoundary(options, indentCount + 1, newLine, cancellationToken);

            if (result.AttributeLists.Count == 0)
            {
                return (result, changed);
            }

            (result, bool boundariesChanged) =
                result.ReformatAttributeExteriorBoundaries(options, indentCount, newLine, cancellationToken);

            changed |= boundariesChanged;

            bool remainderMultiline =
                !result.AttributeLists.Last().CloseBracketToken.GetNextToken().Span.ConnectsOnTheSameLineWith(
                    result.Identifier.Span,
                    result.SyntaxTree,
                    cancellationToken
                );

            bool splitForWidth =
                !remainderMultiline
                && indentationWalker.IsLeading(node)
                && indentationWalker.IsMaxLineLengthExceeded(node, result, options);

            (TypeParameterSyntax sequenced, bool sequenceChanged) =
                result.NormalizeAttributeSequence(
                    options,
                    indentCount,
                    newLine,
                    cancellationToken,
                    remainderMultiline || splitForWidth
                );

            return (sequenced, changed || sequenceChanged);
        }

        /// <summary>
        /// Normalizes indentation and comment placement and removes gaps at the inter-list and last-list/following-token
        /// boundaries at the entry baseline, preserving inline placement and comment content.
        /// The shared sequence operation then selects the split layout.
        /// </summary>
        /// <example>At entry baseline 1 with default options:
        /// <code><![CDATA[
        /// // Before:
        ///     [A]
        ///
        ///     [B] T
        /// // After:
        ///     [A]
        ///     [B] T
        /// // Before and after (unchanged):
        ///     [A] [B] T
        /// ]]></code></example>
        private (TypeParameterSyntax Node, bool Changed) ReformatAttributeExteriorBoundaries(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            List<SyntaxNodeOrToken> parts = [];

            foreach (AttributeListSyntax list in node.AttributeLists)
            {
                parts.Add(list);
            }

            parts.Add(node.AttributeLists.Last().CloseBracketToken.GetNextToken());

            return node.ReformatBoundaries(
                parts,
                BoundaryLayout.Attached(indentCount, breakRequired: false),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>
        /// Normalizes only the variance/identifier boundary: an authored break places the identifier at the supplied
        /// continuation level and removes gaps; inline spacing and comment-guarded inline placement are preserved.
        /// </summary>
        /// <example>At continuation level 2 with default options:
        /// <code><![CDATA[
        /// // Before:
        ///     out
        ///
        /// T
        /// // After:
        ///     out
        ///         T
        /// // Before and after (unchanged):
        ///     in  T
        /// ]]></code></example>
        private (TypeParameterSyntax Node, bool Changed) ReformatVarianceBoundary(
            FormattingOptions options,
            uint continuationIndentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.VarianceKeyword.RawKind == 0
                ? (node, false)
                : node.ReformatBoundaries(
                    [node.VarianceKeyword, node.Identifier],
                    BoundaryLayout.Attached(continuationIndentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );
    }

    extension(TypeParameterSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this type parameter's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [A] [B]  in  T
        /// // After:
        /// [A][B] in T
        /// ]]></code></example>
        internal (TypeParameterSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this type parameter's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.VarianceKeyword) => InlineSeparator.Space,
                _ when right.Is(node.Identifier) => InlineSeparator.Space,
                _ when right.Is(node.VarianceKeyword) => InlineSeparator.Space,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ => null
            };
    }
}

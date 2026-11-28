using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ListPatternSyntaxExtensions
{
    private const uint CompactTextLimit = 50;

    extension(ListPatternSyntax node)
    {
        /// <summary>
        /// Formats the brackets, entry starts, commas and designation of a list pattern at its baseline B: entries
        /// and interior comments use B + 1, <c>]</c> uses B. A multiline list chops, joining whitespace-only comma
        /// breaks and removing gaps; a trailing comma stays. A compact list expands when <see cref="WillExpand"/>
        /// selects it; compact and multiline empty lists keep their shape. A separated designation keeps its break
        /// at B + 1 without gaps. The host places <c>[</c>; entry interiors stay with their owners.
        /// </summary>
        /// <example>At baseline 3 with four-space indentation:
        /// <code>
        /// // Before:
        ///             [1
        ///             , .. var rest
        ///
        ///             ]
        ///
        ///             items
        /// // After:
        ///             [
        ///                 1,
        ///                 .. var rest
        ///             ]
        ///                 items
        /// // Before and after (unchanged):
        ///             [1, ..] items
        /// </code></example>
        internal (ListPatternSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            bool expanded =
                node.IsAuthoredMultiline(options, indentationWalker, cancellationToken)
                || node.WillExpand(options, indentationWalker, cancellationToken);

            (ListPatternSyntax result, bool joined) = node.JoinCommas(cancellationToken);

            (result, bool normalized) =
                result.ReformatSeparatedListBoundaries(
                    result.OpenBracketToken,
                    result.Patterns.GetWithSeparators(),
                    result.CloseBracketToken,
                    options,
                    indentCount,
                    expanded && result.Patterns.Count > 0,
                    newLine,
                    cancellationToken
                );

            bool designationChanged = false;

            if (result.Designation is { } designation)
            {
                (result, designationChanged) =
                    result.ReformatBoundaries(
                        [result.CloseBracketToken, designation],
                        BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            return (
                result,
                joined
                || normalized
                || designationChanged
            );
        }

        /// <summary>
        /// Predicts whether this list will be multiline after its own formatting at its current position:
        /// it already spans lines, <see cref="WillExpand"/> expands it, or its designation is separated, since that
        /// break is kept. Read-only.
        /// </summary>
        /// <example>
        /// <c>[1000000000, 2000000000, 300000000, 400000000, 500]</c> returns true (longer than 50 characters);
        /// <c>[1, 2]</c> with <c>row</c> on the next line returns true; <c>[1, ..]</c> at default width returns false.
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsAuthoredMultiline(options, indentationWalker, cancellationToken)
            || node.WillExpand(options, indentationWalker, cancellationToken)
            || (
                node.Designation is { } designation
                && !node.CloseBracketToken.Span.ConnectsOnTheSameLineWith(
                    designation.Span,
                    node.SyntaxTree,
                    cancellationToken
                )
            );

        /// <summary>
        /// Whether this list is authored multiline: a break remains at an owned boundary or inside an entry that
        /// will be multiline. A break inside an entry that the entry's owner will join does not count.
        /// </summary>
        /// <example>See <see cref="MultilinePredictionExtensions"/> for the shared rule.</example>
        private bool IsAuthoredMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsAuthoredMultiline(
                node.OpenBracketToken,
                node.Patterns.GetWithSeparators(),
                node.CloseBracketToken,
                options,
                indentationWalker,
                cancellationToken
            );

        /// <summary>
        /// Decides expansion of a nonempty compact list: the local <c>[…]</c>, measured as joined when only joining
        /// breaks span lines, is longer than 50 characters, an
        /// entry will become multiline, or the line exceeds max width. There is no entry-count condition.
        /// </summary>
        /// <example>
        /// <code>
        /// [1000000000, 2000000000, 300000000, 400000000, 50]   // false: exactly 50 characters
        /// [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12]              // false: short despite many entries
        /// [1000000000, 2000000000, 300000000, 400000000, 500]  // true: 51 characters
        /// </code></example>
        private bool WillExpand(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.Patterns.Count > 0
            && (
                // A list that is not authored multiline has only breaks that join, so it measures as joined.
                (
                    node.HasMultilineSpan(cancellationToken)
                        ? node.OpenBracketToken.IsJoinedSyntaxWidthExceeded(
                            node.CloseBracketToken,
                            CompactTextLimit,
                            options.IndentSize,
                            cancellationToken
                        )
                        : node.OpenBracketToken.IsSyntaxWidthExceeded(
                            node.CloseBracketToken,
                            CompactTextLimit,
                            options.IndentSize,
                            cancellationToken
                        )
                )
                || node.Patterns.Any(entry => entry.WillBeMultiline(options, indentationWalker, cancellationToken))
                || indentationWalker.IsMaxLineLengthExceeded(node, node, options)
            );

        /// <summary>
        /// Joins whitespace-only breaks before commas without a separator; comment-guarded commas stay.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// [
        ///     1
        ///     , ..
        /// ]
        /// // After this operation only:
        /// [
        ///     1, ..
        /// ]
        /// </code></example>
        private (ListPatternSyntax Node, bool Changed) JoinCommas(CancellationToken cancellationToken)
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 0; index < node.Patterns.SeparatorCount; index++)
            {
                SyntaxToken previous = node.Patterns[index].GetLastToken();
                SyntaxToken comma = node.Patterns.GetSeparator(index);

                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                    previous.JoinWhitespaceOnlyBoundary(comma, default, cancellationToken);

                if (changed)
                {
                    replacements[previous] = previous.WithTrailingTrivia(trailing);
                    replacements[comma] = comma.WithLeadingTrivia(leading);
                }
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }
    }

    extension(ListPatternSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this list pattern's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [ 1 ,  2 ]  items
        /// // After:
        /// [1, 2] items
        /// ]]></code></example>
        internal (ListPatternSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this list pattern's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.IsSeparatorOf(node.Patterns) && right.IsIn(node.Patterns) => InlineSeparator.Space,
                _ when left.Is(node.OpenBracketToken) => InlineSeparator.None,
                _ when left.IsIn(node.Patterns) => InlineSeparator.None,
                _ when left.Is(node.CloseBracketToken) => InlineSeparator.Space,
                _ when right.Is(node.CloseBracketToken) => InlineSeparator.None,
                _ => null
            };
    }
}

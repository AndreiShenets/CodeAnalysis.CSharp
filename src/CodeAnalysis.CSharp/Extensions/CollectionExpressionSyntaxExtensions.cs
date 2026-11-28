using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class CollectionExpressionSyntaxExtensions
{
    private const uint CompactTextLimit = 50;

    extension(CollectionExpressionSyntax node)
    {
        /// <summary>
        /// Formats the brackets, entry starts and commas of a collection expression at its baseline B: entries and
        /// interior comments use B + 1, <c>]</c> uses B. A multiline collection chops, joining whitespace-only comma
        /// breaks and removing gaps. A compact collection expands when <see cref="WillExpand"/> selects it; compact
        /// and multiline empty collections keep their shape. The host places <c>[</c>; entry interiors stay with
        /// their owners.
        /// </summary>
        /// <example>At baseline 2 with four-space indentation:
        /// <code>
        /// // Before:
        ///         [1, 2
        ///         , 3
        ///
        ///         ]
        /// // After:
        ///         [
        ///             1,
        ///             2,
        ///             3
        ///         ]
        /// // Before and after (unchanged):
        ///         [1, 2]
        /// </code></example>
        internal (CollectionExpressionSyntax Node, bool Changed) ReformatLayout(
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

            (CollectionExpressionSyntax result, bool joined) = node.JoinCommas(cancellationToken);

            (result, bool normalized) =
                result.ReformatSeparatedListBoundaries(
                    result.OpenBracketToken,
                    result.Elements.GetWithSeparators(),
                    result.CloseBracketToken,
                    options,
                    indentCount,
                    expanded,
                    newLine,
                    cancellationToken
                );

            return (result, joined || normalized);
        }

        /// <summary>
        /// Predicts whether this collection will be multiline after its own formatting at its current position:
        /// it already spans lines, or <see cref="WillExpand"/> expands it. Read-only.
        /// </summary>
        /// <example>
        /// <c>[1000000000000000, 2000000000000000, 3000000000000]</c> returns true (longer than 50 characters);
        /// <c>[1, 2]</c> at default width returns false.
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsAuthoredMultiline(options, indentationWalker, cancellationToken)
            || node.WillExpand(options, indentationWalker, cancellationToken);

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
                node.Elements.GetWithSeparators(),
                node.CloseBracketToken,
                options,
                indentationWalker,
                cancellationToken
            );

        /// <summary>
        /// Decides expansion of a nonempty compact collection: the local <c>[…]</c>, measured as joined when only
        /// joining breaks span lines, is longer than 50 characters,
        /// an entry will become multiline, or the line exceeds max width. There is no entry-count condition, and a
        /// compact collection starting its own line stays compact.
        /// </summary>
        /// <example>
        /// <code>
        /// [1000000000000000, 2000000000000000, 300000000000]   // false: exactly 50 characters
        /// [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14]       // false: short despite many entries
        /// [x => { return x; }]                                  // true: the entry will become multiline
        /// </code></example>
        private bool WillExpand(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.Elements.Count > 0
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
                || node.Elements.Any(entry => entry.WillBeMultiline(options, indentationWalker, cancellationToken))
                || indentationWalker.IsMaxLineLengthExceeded(node, node, options)
                || (
                    node.HasMultilineSpan(cancellationToken)
                    && indentationWalker.IsJoinedMaxLineLengthExceeded(
                        node,
                        node,
                        node.OpenBracketToken,
                        node.CloseBracketToken,
                        options
                    )
                )
            );

        /// <summary>
        /// Joins whitespace-only breaks before commas without a separator; comment-guarded commas stay.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// [
        ///     1
        ///     , 2
        /// ]
        /// // After this operation only:
        /// [
        ///     1, 2
        /// ]
        /// </code></example>
        private (CollectionExpressionSyntax Node, bool Changed) JoinCommas(CancellationToken cancellationToken)
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 0; index < node.Elements.SeparatorCount; index++)
            {
                SyntaxToken previous = node.Elements[index].GetLastToken();
                SyntaxToken comma = node.Elements.GetSeparator(index);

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

    extension(CollectionExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this collection expression's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [ 1 ,  2 ]
        /// // After:
        /// [1, 2]
        /// ]]></code></example>
        internal (CollectionExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this collection expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.IsSeparatorOf(node.Elements) && right.IsIn(node.Elements) => InlineSeparator.Space,
                _ when left.Is(node.OpenBracketToken) => InlineSeparator.None,
                _ when left.IsIn(node.Elements) => InlineSeparator.None,
                _ when right.Is(node.CloseBracketToken) => InlineSeparator.None,
                _ => null
            };
    }
}

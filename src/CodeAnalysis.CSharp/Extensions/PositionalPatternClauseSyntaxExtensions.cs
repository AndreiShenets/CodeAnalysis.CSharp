using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class PositionalPatternClauseSyntaxExtensions
{
    private const uint CompactTextLimit = 50;

    extension(PositionalPatternClauseSyntax node)
    {
        /// <summary>
        /// Formats the parentheses, subpattern starts and commas of a positional pattern clause at its baseline B:
        /// subpatterns and interior comments use B + 1, <c>)</c> uses B. A multiline clause chops, joining
        /// whitespace-only comma breaks and removing gaps. A compact clause expands when <see cref="WillExpand"/>
        /// selects it. The recursive pattern places <c>(</c>; subpattern interiors stay with their owners.
        /// </summary>
        /// <example>At baseline 3 with four-space indentation:
        /// <code>
        /// // Before:
        ///             Point(X: 1
        ///
        ///             , Y: 2)
        /// // After:
        ///             Point(
        ///                 X: 1,
        ///                 Y: 2
        ///             )
        /// // Before and after (unchanged):
        ///             Point(1, 2)
        /// </code></example>
        internal (PositionalPatternClauseSyntax Node, bool Changed) ReformatLayout(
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

            (PositionalPatternClauseSyntax result, bool joined) = node.JoinCommas(cancellationToken);

            (result, bool normalized) =
                result.ReformatSeparatedListBoundaries(
                    result.OpenParenToken,
                    result.Subpatterns.GetWithSeparators(),
                    result.CloseParenToken,
                    options,
                    indentCount,
                    expanded && result.Subpatterns.Count > 0,
                    newLine,
                    cancellationToken
                );

            return (result, joined || normalized);
        }

        /// <summary>
        /// Predicts whether this clause will be multiline after its own formatting at its current position:
        /// it already spans lines, or <see cref="WillExpand"/> expands it. Read-only.
        /// </summary>
        /// <example>
        /// <c>(1000000000, 2000000000, 3000000000, 4000000000, 50000)</c> returns true; <c>(1, 2)</c> returns false.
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
                node.OpenParenToken,
                node.Subpatterns.GetWithSeparators(),
                node.CloseParenToken,
                options,
                indentationWalker,
                cancellationToken
            );

        /// <summary>
        /// Decides expansion of a compact clause: the local <c>(…)</c> is longer than 50 characters, or a
        /// subpattern will become multiline. Neither subpattern count nor line width alone expands it.
        /// </summary>
        /// <example>
        /// <code>
        /// (1, 2, 3, 4, 5, 6, 7)                                   // false: count alone never expands
        /// (1000000000, 2000000000, 3000000000, 4000000000, 50000) // true: longer than 50 characters
        /// </code></example>
        private bool WillExpand(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.Subpatterns.Count > 0
            && (
                node.OpenParenToken.IsSyntaxWidthExceeded(
                    node.CloseParenToken,
                    CompactTextLimit,
                    options.IndentSize,
                    cancellationToken
                )
                || node.Subpatterns.Any(
                    subpattern => subpattern.WillBeMultiline(options, indentationWalker, cancellationToken)
                )
            );

        /// <summary>
        /// Joins whitespace-only breaks before commas without a separator; comment-guarded commas stay.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// Point(
        ///     1
        ///     , 2
        /// )
        /// // After this operation only:
        /// Point(
        ///     1, 2
        /// )
        /// </code></example>
        private (PositionalPatternClauseSyntax Node, bool Changed) JoinCommas(CancellationToken cancellationToken)
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 0; index < node.Subpatterns.SeparatorCount; index++)
            {
                SyntaxToken previous = node.Subpatterns[index].GetLastToken();
                SyntaxToken comma = node.Subpatterns.GetSeparator(index);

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

    extension(PositionalPatternClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this positional pattern clause's own parts to the separators of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// ( 0 ,  0 )
        /// // After:
        /// (0, 0)
        /// ]]></code></example>
        internal (PositionalPatternClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this positional pattern clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.IsIn(node.Subpatterns) => InlineSeparator.None,
                _ when left.IsSeparatorOf(node.Subpatterns) => InlineSeparator.Space,
                _ => null
            };
    }
}

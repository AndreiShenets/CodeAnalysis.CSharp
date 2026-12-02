using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class PropertyPatternClauseSyntaxExtensions
{
    private const uint CompactTextLimit = 50;

    extension(PropertyPatternClauseSyntax node)
    {
        /// <summary>
        /// Formats the braces, subpattern starts and commas of a property pattern clause at its baseline B:
        /// subpatterns and interior comments use B + 1, <c>}</c> uses B. A multiline clause chops, joining
        /// whitespace-only comma breaks and removing gaps; a trailing comma stays. A compact clause expands when
        /// <see cref="WillExpand"/> selects it; compact and multiline empty clauses keep their shape. The
        /// recursive pattern places <c>{</c>; subpattern interiors stay with their owners.
        /// </summary>
        /// <example>At baseline 3 with four-space indentation:
        /// <code>
        /// // Before:
        ///             { Name: "A"
        ///
        ///             , Age: &gt; 18 }
        /// // After:
        ///             {
        ///                 Name: "A",
        ///                 Age: &gt; 18
        ///             }
        /// // Before and after (unchanged):
        ///             { Age: &gt; 18 }
        /// </code></example>
        internal (PropertyPatternClauseSyntax Node, bool Changed) ReformatLayout(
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

            (PropertyPatternClauseSyntax result, bool joined) = node.JoinCommas(cancellationToken);

            (result, bool normalized) =
                result.ReformatSeparatedListBoundaries(
                    result.OpenBraceToken,
                    result.Subpatterns.GetWithSeparators(),
                    result.CloseBraceToken,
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
        /// <c>{ X: 1000000000000000000, Y: -2000000000000000000 }</c> returns true (longer than 50 characters);
        /// <c>{ Age: &gt; 18 }</c> at default width returns false.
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
                node.OpenBraceToken,
                node.Subpatterns.GetWithSeparators(),
                node.CloseBraceToken,
                options,
                indentationWalker,
                cancellationToken
            );

        /// <summary>
        /// Decides expansion of a nonempty compact clause: the local <c>{…}</c> is longer than 50 characters, a
        /// subpattern will become multiline, or the line exceeds max width. There is no subpattern-count condition.
        /// </summary>
        /// <example>
        /// <code>
        /// { A: 1, B: 2, C: 3, D: 4, E: 5 }                    // false: short despite five subpatterns
        /// { X: 1000000000000000000, Y: -2000000000000000000 } // true: longer than 50 characters
        /// </code></example>
        private bool WillExpand(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.Subpatterns.Count > 0
            && (
                // Breaks that stay are caught by the other triggers, so the range measures as joined.
                node.OpenBraceToken.IsJoinedSyntaxWidthExceeded(
                    node.CloseBraceToken,
                    CompactTextLimit,
                    options.IndentSize,
                    cancellationToken
                )
                || node.Subpatterns.Any(
                    subpattern => subpattern.WillBeMultiline(options, indentationWalker, cancellationToken)
                )
                // A compact clause that spans lines has only breaks its entries will join, so its line measures as
                // joined.
                || (
                    node.HasMultilineSpan(cancellationToken)
                        ? indentationWalker.IsJoinedMaxLineLengthExceeded(
                            node,
                            node,
                            node.OpenBraceToken,
                            node.CloseBraceToken,
                            options
                        )
                        : indentationWalker.IsMaxLineLengthExceeded(node, node, options)
                )
            );

        /// <summary>
        /// Joins whitespace-only breaks before commas without a separator; comment-guarded commas stay.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// {
        ///     A: 1
        ///     , B: 2
        /// }
        /// // After this operation only:
        /// {
        ///     A: 1, B: 2
        /// }
        /// </code></example>
        private (PropertyPatternClauseSyntax Node, bool Changed) JoinCommas(CancellationToken cancellationToken)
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

    extension(PropertyPatternClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this property pattern clause's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// {  A: 1 ,  B: 2  }
        /// // After:
        /// { A: 1, B: 2 }
        /// ]]></code></example>
        internal (PropertyPatternClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this property pattern clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
                _ when left.IsSeparatorOf(node.Subpatterns) => InlineSeparator.Space,
                _ when right.IsSeparatorOf(node.Subpatterns) => InlineSeparator.None,
                _ when right.Is(node.CloseBraceToken) => InlineSeparator.Space,
                _ => null
            };
    }
}

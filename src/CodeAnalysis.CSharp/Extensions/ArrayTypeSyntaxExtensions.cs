using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ArrayTypeSyntaxExtensions
{
    extension(ArrayTypeSyntax node)
    {
        /// <summary>
        /// Formats the array type's owned boundaries at type baseline B: element type / first rank and each
        /// rank / following rank. A whitespace-only break joins with no separator; already-inline spacing stays.
        /// Protective trivia keeps a rank on its own line at B + 1, with gaps removed. Element-type and rank
        /// interiors stay with their owners; there is no width step.
        /// </summary>
        /// <example>At field level 1:
        /// <code>
        /// // Before:
        ///     System.Tuple&lt;int&gt;
        ///     []
        ///
        ///     [,] first;
        ///     int // keep
        ///     [] second;
        /// // After:
        ///     System.Tuple&lt;int&gt;[][,] first;
        ///     int // keep
        ///         [] second;
        /// // Before and after (unchanged):
        ///     int [] [,] spaced;
        /// </code></example>
        internal (ArrayTypeSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            ArrayTypeSyntax result = node;
            bool changed = false;

            for (int index = 0; index < node.RankSpecifiers.Count; index++)
            {
                (result, bool rankChanged) =
                    result.ReformatHeaderBoundary(
                        result.GetTokenBeforeRank(index),
                        result.RankSpecifiers[index],
                        default,
                        indentCount + 1,
                        options,
                        newLine,
                        cancellationToken
                    );

                changed |= rankChanged;
            }

            return (result, changed);
        }

        /// <summary>
        /// Predicts whether this type will be multiline after formatting: a protected rank break remains, or the
        /// element type or a rank will be multiline. Read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// int
        ///     []            // false: the break joins
        /// int // keep
        ///     []            // true: the guarded break remains
        /// </code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            for (int index = 0; index < node.RankSpecifiers.Count; index++)
            {
                SyntaxToken previous = node.GetTokenBeforeRank(index);
                ArrayRankSpecifierSyntax rank = node.RankSpecifiers[index];

                if (!previous.Span.ConnectsOnTheSameLineWith(rank.OpenBracketToken.Span, node.SyntaxTree, cancellationToken)
                    && !previous.JoinWhitespaceOnlyBoundary(rank, default, cancellationToken).Changed
                )
                {
                    return true;
                }
            }

            return node.ElementType.WillBeMultiline(options, indentationWalker, cancellationToken)
                || node.RankSpecifiers.Any(rank => rank.WillBeMultiline(options, indentationWalker, cancellationToken));
        }

        /// <summary>
        /// Returns the token before the rank at <paramref name="index"/>: the element type's last token for the
        /// first rank, otherwise the preceding rank's <c>]</c>.
        /// </summary>
        /// <example>For <c>int[][,]</c>: 0 returns <c>int</c>, 1 returns the first <c>]</c>.</example>
        private SyntaxToken GetTokenBeforeRank(int index) =>
            index == 0
                ? node.ElementType.GetLastToken()
                : node.RankSpecifiers[index - 1].CloseBracketToken;
    }

    extension(ArrayTypeSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this array type's own parts to the separators of Roslyn's default C# formatter.
        /// Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// int [] []
        /// // After:
        /// int[][]
        /// ]]></code></example>
        internal (ArrayTypeSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this array type's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.ElementType) => InlineSeparator.None,
                _ when left.IsIn(node.RankSpecifiers) => InlineSeparator.None,
                _ => null
            };
    }
}

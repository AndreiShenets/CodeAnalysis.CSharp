using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class TupleTypeSyntaxExtensions
{
    private const uint CompactTextLimit = 50;

    extension(TupleTypeSyntax node)
    {
        /// <summary>
        /// Formats the parentheses, element starts and commas of a tuple type at baseline B, the level of the code
        /// leading the <c>(</c> line: elements and interior comments use B + 1, <c>)</c> uses B. An authored
        /// multiline tuple chops, joining whitespace-only comma breaks and removing gaps. A compact tuple chops when
        /// its own <c>(…)</c> is longer than 50 characters or its line, measured in the available parent context,
        /// exceeds the maximum length. The host places <c>(</c>; element interiors stay with their owners.
        /// </summary>
        /// <example>At field level 1 and max_line_length = 27:
        /// <code>
        /// // Before:
        ///     (int First,
        ///
        ///         long Second
        ///     , string Third) values;
        ///     (int First, long Second)
        ///         value;
        /// // After:
        ///     (
        ///         int First,
        ///         long Second,
        ///         string Third
        ///     ) values;
        ///     (
        ///         int First,
        ///         long Second
        ///     )
        ///         value;
        /// // Before and after (unchanged):
        ///     ( int ,  long ) spaced;
        /// </code></example>
        internal (TupleTypeSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            // An opener sharing its line takes its baseline from code before the tuple, which a reconciled, detached
            // tuple cannot see, so the closer then resolves in context.
            TupleTypeSyntax contextual = indentationWalker.GetInContext(node);

            uint indentCount =
                indentationWalker.GetIndentCount(
                    indentationWalker.IsLeading(contextual.OpenParenToken)
                        ? node.CloseParenToken
                        : contextual.CloseParenToken
                );

            bool expanded =
                node.IsAuthoredMultiline(options, indentationWalker, cancellationToken)
                || node.IsCompactTextLimitExceeded(options, cancellationToken);

            (TupleTypeSyntax result, bool changed) =
                node.Reformat(options, indentCount, expanded, newLine, cancellationToken);

            if (expanded || !node.ExceedsWidthBeforeFollowingReduction(result, options, indentationWalker, cancellationToken))
            {
                return (result, changed);
            }

            (result, bool chopped) =
                result.Reformat(options, indentCount, true, newLine, cancellationToken);

            return (result, changed || chopped);
        }

        /// <summary>
        /// Predicts whether this tuple will be multiline after its own formatting at its current position: it is
        /// authored multiline, its <c>(…)</c> is longer than 50 characters, or its line is too long. Read-only.
        /// </summary>
        /// <example>At default width:
        /// <code>
        /// (int, long)                                            // false
        /// (long First, long Second, long Third, long Fourths)    // true: 51 characters
        /// (int,
        ///     long)                                              // true
        /// </code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsAuthoredMultiline(options, indentationWalker, cancellationToken)
            || node.IsCompactTextLimitExceeded(options, cancellationToken)
            || node.ExceedsWidthBeforeFollowingReduction(node, options, indentationWalker, cancellationToken);

        /// <summary>
        /// Tests whether the candidate's line exceeds the maximum width in the tuple's parent context while the
        /// reduction to its right, the following parameter chop or value split, does not make it fit. Read-only. A
        /// compact tuple that spans lines has only breaks its elements will join, so it measures as joined.
        /// </summary>
        /// <example>At max_line_length = 40 and declaration level 1:
        /// <code>
        /// (int A, int B) M(int value, string t) => default;   // false: the parameters chop first
        /// (long First, long Second) LongMethodName() => default; // true: no parameter to chop
        /// </code></example>
        private bool ExceedsWidthBeforeFollowingReduction(
            TupleTypeSyntax candidate,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            bool joined = candidate.HasMultilineSpan(cancellationToken);

            if (!(
                    joined
                        ? indentationWalker.IsJoinedMaxLineLengthExceeded(
                            node,
                            candidate,
                            candidate.OpenParenToken,
                            candidate.CloseParenToken,
                            options
                        )
                        : indentationWalker.IsMaxLineLengthExceeded(node, candidate, options)
                )
            )
            {
                return false;
            }

            TupleTypeSyntax contextual = (TupleTypeSyntax)indentationWalker.GetInContext(node, candidate);

            return !contextual.FitsAfterFollowingReduction(
                contextual.OpenParenToken,
                options,
                cancellationToken,
                joined
            );
        }

        /// <summary>
        /// Whether this list is authored multiline: a break remains at an owned boundary or inside an element that
        /// will be multiline. A break inside an element that the element's owner will join does not count.
        /// </summary>
        /// <example>See <see cref="MultilinePredictionExtensions"/> for the shared rule.</example>
        private bool IsAuthoredMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsAuthoredMultiline(
                node.OpenParenToken,
                node.Elements.GetWithSeparators(),
                node.CloseParenToken,
                options,
                indentationWalker,
                cancellationToken
            );

        /// <summary>Whether the tuple's own <c>(…)</c> syntax width is longer than 50 characters.</summary>
        /// <example>
        /// <code>
        /// (long First, long Second, long Third, long Fourth)     // false: exactly 50 characters
        /// (int, int, int, int, int, int, int, int)               // false: element count alone never chops
        /// </code></example>
        private bool IsCompactTextLimitExceeded(FormattingOptions options, CancellationToken cancellationToken) =>
            // Breaks that stay are caught by the other triggers, so the range measures as joined.
            node.OpenParenToken.IsJoinedSyntaxWidthExceeded(
                node.CloseParenToken,
                CompactTextLimit,
                options.IndentSize,
                cancellationToken
            );

        /// <summary>
        /// Joins whitespace-only comma breaks, then normalizes element, comma and closer boundaries at the supplied
        /// baseline, chopped when <paramref name="expanded"/>. Element interiors and the opener are unchanged.
        /// </summary>
        /// <example>At baseline 1 with expanded = true:
        /// <code>
        /// // Before:
        ///     (int
        ///     , long)
        /// // After:
        ///     (
        ///         int,
        ///         long
        ///     )
        /// </code></example>
        private (TupleTypeSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            bool expanded,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (TupleTypeSyntax result, bool joined) = node.JoinCommas(cancellationToken);

            (result, bool normalized) =
                result.ReformatSeparatedListBoundaries(
                    result.OpenParenToken,
                    result.Elements.GetWithSeparators(),
                    result.CloseParenToken,
                    options,
                    indentCount,
                    expanded,
                    newLine,
                    cancellationToken
                );

            return (result, joined || normalized);
        }

        /// <summary>
        /// Joins whitespace-only breaks before commas without a separator; comment-guarded commas stay.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// (int
        ///     , long)
        /// // After this operation only:
        /// (int, long)
        /// </code></example>
        private (TupleTypeSyntax Node, bool Changed) JoinCommas(CancellationToken cancellationToken)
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

    extension(TupleTypeSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this tuple type's own parts to the separators of Roslyn's default C# formatter.
        /// Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// ( T ,  U )
        /// // After:
        /// (T, U)
        /// ]]></code></example>
        internal (TupleTypeSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this tuple type's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.IsIn(node.Elements) => InlineSeparator.None,
                _ when left.IsSeparatorOf(node.Elements) => InlineSeparator.Space,
                _ => null
            };
    }
}

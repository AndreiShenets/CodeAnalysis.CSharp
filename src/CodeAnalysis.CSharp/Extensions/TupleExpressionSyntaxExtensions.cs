using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class TupleExpressionSyntaxExtensions
{
    private const uint CompactTextLimit = 50;

    extension(TupleExpressionSyntax node)
    {
        /// <summary>
        /// Formats the parentheses, element starts and commas of a tuple expression at its baseline B: elements and
        /// interior comments use B + 1, <c>)</c> uses B. A multiline tuple chops, joining whitespace-only comma
        /// breaks and removing gaps. A compact tuple expands when <see cref="WillExpand"/> selects it. The host
        /// places <c>(</c>; element interiors, including <c>name:</c> parts, stay with their argument owners.
        /// </summary>
        /// <example>At baseline 2 with four-space indentation:
        /// <code>
        /// // Before:
        ///         (first: 1,
        ///
        ///             second: 2
        ///         , third: 3)
        /// // After:
        ///         (
        ///             first: 1,
        ///             second: 2,
        ///             third: 3
        ///         )
        /// // Before and after (unchanged):
        ///         (first: 1, second: 2)
        /// </code></example>
        internal (TupleExpressionSyntax Node, bool Changed) ReformatLayout(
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

            (TupleExpressionSyntax result, bool joined) = node.JoinCommas(cancellationToken);

            (result, bool normalized) =
                result.ReformatSeparatedListBoundaries(
                    result.OpenParenToken,
                    result.Arguments.GetWithSeparators(),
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
        /// Predicts whether this tuple will be multiline after its own formatting at its current position:
        /// it already spans lines, or <see cref="WillExpand"/> expands it. Read-only.
        /// </summary>
        /// <example>
        /// <c>(x =&gt; { return x; }, 1)</c> returns true (an element will become multiline); <c>(1, 2, 3, 4)</c>
        /// returns false.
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
                node.Arguments.GetWithSeparators(),
                node.CloseParenToken,
                options,
                indentationWalker,
                cancellationToken
            );

        /// <summary>
        /// Decides expansion of a compact tuple: the local <c>(…)</c> is longer than 50 characters, or an element
        /// will become multiline. Neither element count nor line width alone expands it. A compact tuple that spans
        /// lines has only breaks that join, so it measures as joined.
        /// </summary>
        /// <example>
        /// <code>
        /// (1000000000000000, 2000000000000000, 300000000000)   // false: exactly 50 characters
        /// (1, 2, 3, 4, 5, 6)                                   // false: count alone never expands
        /// (x => { return x; }, 1)                              // true: the first element will become multiline
        /// (10, 20, 30)                                         // false at any max width
        /// </code></example>
        private bool WillExpand(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            (
                node.HasMultilineSpan(cancellationToken)
                    ? node.OpenParenToken.IsJoinedSyntaxWidthExceeded(
                        node.CloseParenToken,
                        CompactTextLimit,
                        options.IndentSize,
                        cancellationToken
                    )
                    : node.OpenParenToken.IsSyntaxWidthExceeded(
                        node.CloseParenToken,
                        CompactTextLimit,
                        options.IndentSize,
                        cancellationToken
                    )
            )
            || node.Arguments.Any(
                argument => argument.WillBeMultiline(options, indentationWalker, cancellationToken)
            );

        /// <summary>
        /// Joins whitespace-only breaks before commas without a separator; comment-guarded commas stay.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// (
        ///     1
        ///     , 2
        /// )
        /// // After this operation only:
        /// (
        ///     1, 2
        /// )
        /// </code></example>
        private (TupleExpressionSyntax Node, bool Changed) JoinCommas(CancellationToken cancellationToken)
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 0; index < node.Arguments.SeparatorCount; index++)
            {
                SyntaxToken previous = node.Arguments[index].GetLastToken();
                SyntaxToken comma = node.Arguments.GetSeparator(index);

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

    extension(TupleExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this tuple expression's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// ( b ,  a )
        /// // After:
        /// (b, a)
        /// ]]></code></example>
        internal (TupleExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this tuple expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ when left.IsIn(node.Arguments) => InlineSeparator.None,
                _ when left.IsSeparatorOf(node.Arguments) => InlineSeparator.Space,
                _ => null
            };
    }
}

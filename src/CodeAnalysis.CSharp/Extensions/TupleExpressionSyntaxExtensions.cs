using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class TupleExpressionSyntaxExtensions
{
    private const int CompactEntryLimit = 3;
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
                node.IsMultiline(cancellationToken)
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
        /// <c>(1, 2, 3, 4)</c> returns true (more than three elements); <c>(1, 2)</c> at default width returns false.
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.HasMultilineSpan(cancellationToken)
            || node.WillExpand(options, indentationWalker, cancellationToken);

        /// <summary>
        /// Decides expansion of a compact tuple: it has more than three elements, the local <c>(…)</c> is longer
        /// than 50 characters, or an element will become multiline. Line width alone never expands it.
        /// </summary>
        /// <example>
        /// <code>
        /// (1000000000000000, 2000000000000000, 300000000000)   // false: three elements, exactly 50 characters
        /// (1, 2, 3, 4)                                         // true: four elements
        /// (x => { return x; }, 1)                              // true: the first element will become multiline
        /// (10, 20, 30)                                         // false at any max width
        /// </code></example>
        private bool WillExpand(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            !node.IsMultiline(cancellationToken)
            && (
                node.Arguments.Count > CompactEntryLimit
                || node.OpenParenToken.IsSyntaxWidthExceeded(
                    node.CloseParenToken,
                    CompactTextLimit,
                    options.IndentSize,
                    cancellationToken
                )
                || node.Arguments.Any(
                    argument => argument.WillBeMultiline(options, indentationWalker, cancellationToken)
                )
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

        private bool IsMultiline(CancellationToken cancellationToken) =>
            !node.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                node.CloseParenToken.Span,
                node.SyntaxTree,
                cancellationToken
            );
    }
}

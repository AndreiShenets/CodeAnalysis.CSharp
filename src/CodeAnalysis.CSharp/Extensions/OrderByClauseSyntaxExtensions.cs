using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class OrderByClauseSyntaxExtensions
{
    /// <summary>An orderby clause whose single-line text is longer than this chops.</summary>
    private const uint ChopTextLimit = 50;

    extension(OrderByClauseSyntax node)
    {
        /// <summary>
        /// Chops the orderings: each starts its own line one level past the <c>orderby</c> line, and a
        /// whitespace-only break before a comma joins it to its ordering. A comma kept separated by protective
        /// trivia uses the ordering level. Ordering interiors stay with their owners. See <see cref="WillChop"/>.
        /// </summary>
        /// <example>At default options, with the clause at baseline 3:
        /// <code>
        /// // Before:
        /// orderby item % 2, item % 3,
        ///     item descending
        /// // After:
        /// orderby
        ///     item % 2,
        ///     item % 3,
        ///     item descending
        /// </code>
        /// <c>orderby item % 2, item descending</c> is unchanged.
        /// </example>
        internal (OrderByClauseSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (!node.WillChop(indentationWalker, options, cancellationToken))
            {
                return (node, false);
            }

            uint entryIndentCount = indentationWalker.GetIndentCount(node) + 1;

            (OrderByClauseSyntax result, bool commasJoined) = node.JoinCommas(cancellationToken);

            (result, bool firstChanged) =
                result.ReformatBoundaries(
                    [result.OrderByKeyword, result.Orderings[0]],
                    BoundaryLayout.Structural(entryIndentCount, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            bool entriesChanged = false;

            for (int index = 1; index < result.Orderings.Count; index++)
            {
                (result, bool commaChanged) =
                    result.ReformatBoundaries(
                        [result.Orderings[index - 1], result.Orderings.GetSeparator(index - 1)],
                        BoundaryLayout.Structural(entryIndentCount, breakRequired: false),
                        options,
                        newLine,
                        cancellationToken
                    );

                (result, bool entryChanged) =
                    result.ReformatBoundaries(
                        [result.Orderings.GetSeparator(index - 1), result.Orderings[index]],
                        BoundaryLayout.Structural(entryIndentCount, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                entriesChanged |= commaChanged || entryChanged;
            }

            return (result, commasJoined || firstChanged || entriesChanged);
        }

        /// <summary>
        /// Predicts whether this clause will be multiline after formatting: it is multiline now, or its syntax
        /// width chops it.
        /// </summary>
        /// <example><c>orderby item % 2, item descending</c>: false.</example>
        internal bool WillBeMultiline(FormattingOptions options, CancellationToken cancellationToken) =>
            node.HasMultilineSpan(cancellationToken)
            || node.GetFirstToken().IsSyntaxWidthExceeded(
                node.GetLastToken(),
                ChopTextLimit,
                options.IndentSize,
                cancellationToken
            );

        /// <summary>
        /// Tests the chop triggers: an authored break after <c>orderby</c> or around a comma, single-line text
        /// longer than fifty characters, or an overlong line. A break inside one ordering does not chop.
        /// </summary>
        /// <example>
        /// <code>
        /// // false: short and inline
        /// orderby item % 2, item descending
        /// // false: the break is inside the ordering
        /// orderby item
        ///     descending
        /// // true: a break after a comma
        /// orderby item % 2,
        ///     item descending
        /// </code></example>
        private bool WillChop(
            StructuralHonestyIndentationWalker indentationWalker,
            FormattingOptions options,
            CancellationToken cancellationToken
        ) =>
            node.HasListBreak(cancellationToken)
            || node.GetFirstToken().IsSyntaxWidthExceeded(
                node.GetLastToken(),
                ChopTextLimit,
                options.IndentSize,
                cancellationToken
            )
            || indentationWalker.IsMaxLineLengthExceeded(node, node, options);

        /// <summary>
        /// Tests whether a line break separates <c>orderby</c> from its first ordering, or a comma from either
        /// neighboring ordering.
        /// </summary>
        /// <example><c>orderby item, other</c>: false. <c>orderby item,</c> above <c>other</c>: true.</example>
        private bool HasListBreak(CancellationToken cancellationToken)
        {
            SeparatedSyntaxList<OrderingSyntax> orderings = node.Orderings;

            if (!node.IsInline(node.OrderByKeyword, orderings[0].GetFirstToken(), cancellationToken))
            {
                return true;
            }

            for (int index = 0; index < orderings.SeparatorCount; index++)
            {
                SyntaxToken comma = orderings.GetSeparator(index);

                if (!node.IsInline(orderings[index].GetLastToken(), comma, cancellationToken)
                    || !node.IsInline(comma, orderings[index + 1].GetFirstToken(), cancellationToken)
                )
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Joins each comma separated from its preceding ordering by a whitespace-only break, with no separator.
        /// </summary>
        /// <example><c>orderby item</c> above <c>, other</c> becomes <c>orderby item,</c> above <c>other</c> once
        /// placed; a comma kept below a comment stays.</example>
        private (OrderByClauseSyntax Node, bool Changed) JoinCommas(CancellationToken cancellationToken)
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];
            SeparatedSyntaxList<OrderingSyntax> orderings = node.Orderings;

            for (int index = 0; index < orderings.SeparatorCount; index++)
            {
                SyntaxToken last = orderings[index].GetLastToken();
                SyntaxToken comma = orderings.GetSeparator(index);

                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                    last.JoinWhitespaceOnlyBoundary(comma, SyntaxTriviaList.Empty, cancellationToken);

                if (joined)
                {
                    replacements[last] = last.WithTrailingTrivia(trailing);
                    replacements[comma] = comma.WithLeadingTrivia(leading);
                }
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }

        private bool IsInline(SyntaxToken first, SyntaxToken second, CancellationToken cancellationToken) =>
            first.Span.ConnectsOnTheSameLineWith(second.Span, node.SyntaxTree, cancellationToken);
    }

    extension(OrderByClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this order by clause's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// orderby  @item ,  -@item
        /// // After:
        /// orderby @item, -@item
        /// ]]></code></example>
        internal (OrderByClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this order by clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.OrderByKeyword) => InlineSeparator.Space,
                _ when left.IsIn(node.Orderings) => InlineSeparator.None,
                _ when left.IsSeparatorOf(node.Orderings) => InlineSeparator.Space,
                _ => null
            };
    }
}

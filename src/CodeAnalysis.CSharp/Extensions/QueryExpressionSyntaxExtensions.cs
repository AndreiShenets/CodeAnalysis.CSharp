using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class QueryExpressionSyntaxExtensions
{
    /// <summary>A query whose single-line text is longer than this chops.</summary>
    private const uint ChopTextLimit = 50;

    /// <summary>A query with more query clauses than this chops.</summary>
    private const int ChopClauseLimit = 2;

    extension(QueryExpressionSyntax node)
    {
        /// <summary>
        /// Chops this query: its body starts a line at the clause baseline, which is the query's baseline when
        /// <c>from</c> leads its line and one level in otherwise. Only the from-clause / body boundary changes; the
        /// body places its own clauses. See <see cref="WillChop"/> for the triggers.
        /// </summary>
        /// <example>At default options, with the query starting at baseline 3:
        /// <code>
        /// // Before:
        /// var positive =
        ///     from item in items where item > 0 select item;
        /// var all = from item in items select item;
        /// // After (the body then chops its own clauses):
        /// var positive =
        ///     from item in items
        ///     where item > 0 select item;
        /// var all = from item in items select item;
        /// </code>
        /// After <c>return</c> the body starts at the statement baseline + 1:
        /// <code>
        /// return from item in items
        ///     where item > 0 select item;
        /// </code></example>
        internal (QueryExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (!node.WillChop(options, indentationWalker, cancellationToken))
            {
                return (node, false);
            }

            uint clauseIndentCount =
                indentationWalker.IsLeading(node)
                    ? indentationWalker.GetIndentCount(node)
                    : indentationWalker.GetIndentCount(node) + 1;

            return node.ReformatBoundaries(
                [node.FromClause, node.Body],
                BoundaryLayout.Structural(clauseIndentCount, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>
        /// Predicts whether this query will be multiline after formatting: it is multiline now or it chops.
        /// </summary>
        /// <example>
        /// <c>from item in items select item</c>: false. <c>from item in items where item > 0 select item</c>: true,
        /// more than two clauses.
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.WillChop(options, indentationWalker, cancellationToken);

        /// <summary>
        /// Tests the chop triggers: a break between the from clause and body that stays, more than two query clauses, a from clause or body that will
        /// be multiline (an <c>into</c> continuation or a join always is), single-line text longer than fifty
        /// characters, or an overlong line.
        /// </summary>
        /// <example>
        /// <code>
        /// // false: two clauses, short
        /// from item in items select item
        /// // true: three clauses
        /// from item in items where item > 0 select item
        /// // true: a continuation
        /// from item in items group item by item into g select g
        /// </code></example>
        private bool WillChop(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || 1 + node.Body.CountParts() > ChopClauseLimit
            || node.FromClause.WillBeMultiline(options, indentationWalker, cancellationToken)
            || node.Body.WillBeMultiline(options, indentationWalker, cancellationToken)
            || node.GetFirstToken().IsSyntaxWidthExceeded(
                node.GetLastToken(),
                ChopTextLimit,
                options.IndentSize,
                cancellationToken
            )
            || indentationWalker.IsMaxLineLengthExceeded(node, node, options);
    }

    extension(QueryExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this query expression's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// from item in items  select item
        /// // After:
        /// from item in items select item
        /// ]]></code></example>
        internal (QueryExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this query expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.FromClause) => InlineSeparator.Space,
                _ => null
            };
    }
}

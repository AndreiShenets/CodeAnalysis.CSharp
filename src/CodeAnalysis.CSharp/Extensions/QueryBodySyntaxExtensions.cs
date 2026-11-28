using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class QueryBodySyntaxExtensions
{
    extension(QueryBodySyntax node)
    {
        /// <summary>
        /// Chops this body: each clause after the first, the select or group, and an <c>into</c> continuation start
        /// their own lines at the body's clause baseline. The first clause's start belongs to the query or
        /// continuation; clause interiors stay with their owners. See <see cref="WillChop"/> for the triggers.
        /// </summary>
        /// <example>At default options, with the body at baseline 3:
        /// <code>
        /// // Before:
        /// from item in items
        /// where item > 0 orderby item
        ///
        ///         select item;
        /// // After:
        /// from item in items
        /// where item > 0
        /// orderby item
        /// select item;
        /// </code>
        /// <c>from item in items select item</c> is unchanged: its single-line body does not lead its line.
        /// </example>
        internal (QueryBodySyntax Node, bool Changed) ReformatLayout(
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

            return node.ReformatBoundaries(
                node.GetParts(),
                BoundaryLayout.Structural(indentationWalker.GetIndentCount(node), breakRequired: true),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>
        /// Predicts whether this body will be multiline after formatting: it is multiline now, has a continuation,
        /// or one of its parts will be multiline.
        /// </summary>
        /// <example>
        /// <c>where item > 0 select item</c>: false. <c>group item by item into g select g</c>: true.
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.Continuation is not null
            || node.GetParts().Any(part => part.WillBeMultiline(options, indentationWalker, cancellationToken));

        /// <summary>
        /// Counts this body's direct parts: its clauses, its select or group, and a continuation. With the query's
        /// <c>from</c> they give the query's clause count; a continuation always makes the query multiline anyway.
        /// </summary>
        /// <example>
        /// <c>select item</c>: 1. <c>where item > 0 select item</c>: 2. <c>group item by item into g select g</c>: 2.
        /// </example>
        internal int CountParts() =>
            node.Clauses.Count
            + 1
            + (node.Continuation is null ? 0 : 1);

        /// <summary>
        /// Tests the chop triggers: the body leads its line, so its query or continuation has chopped; it is
        /// multiline or will be; or it has a continuation.
        /// </summary>
        /// <example>
        /// <code>
        /// // false: inline after from
        /// from item in items where item > 0 select item
        /// // true: leads its line
        /// from item in items
        /// where item > 0 select item
        /// </code></example>
        private bool WillChop(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            indentationWalker.IsLeading(node)
            || node.WillBeMultiline(options, indentationWalker, cancellationToken);

        /// <summary>
        /// Returns the body's direct parts in source order: clauses, select or group, and the continuation.
        /// </summary>
        /// <example>For <c>where item > 0 group item by item into g select g</c>: the where clause, the group
        /// clause and the <c>into g select g</c> continuation.</example>
        private IEnumerable<SyntaxNode> GetParts()
        {
            foreach (QueryClauseSyntax clause in node.Clauses)
            {
                yield return clause;
            }

            yield return node.SelectOrGroup;

            if (node.Continuation is { } continuation)
            {
                yield return continuation;
            }
        }
    }

    extension(QueryBodySyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this query body's own parts to the separators of Roslyn's default C# formatter.
        /// Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// where item > 0  select item
        /// // After:
        /// where item > 0 select item
        /// ]]></code></example>
        internal (QueryBodySyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this query body's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.SelectOrGroup) => InlineSeparator.Space,
                _ when left.IsIn(node.Clauses) => InlineSeparator.Space,
                _ => null
            };
    }
}

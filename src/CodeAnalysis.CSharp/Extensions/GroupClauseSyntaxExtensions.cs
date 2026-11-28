using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class GroupClauseSyntaxExtensions
{
    extension(GroupClauseSyntax node)
    {
        /// <summary>
        /// Places this clause's parts. The <c>by</c> part starts its own line at the clause baseline + 1 when it is
        /// already separated, either expression will be multiline, or the <c>group</c> line is overlong; a multiline
        /// key then starts below <c>by</c>, one level past the <c>by</c> line. A separated grouped expression uses
        /// the clause baseline + 1. Structural gaps go; breaks are never joined; expression interiors stay with
        /// their owners.
        /// </summary>
        /// <example>At default options, with the clause at baseline 3:
        /// <code>
        /// // Before:
        /// group item by new
        /// {
        ///     Value = item
        /// }
        /// // After (the anonymous object reindents itself):
        /// group item
        ///     by
        ///         new
        ///         {
        ///             Value = item
        ///         }
        /// </code>
        /// <c>group item by new { Value = item }</c> is unchanged.
        /// </example>
        internal (GroupClauseSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            bool keyMultiline =
                node.IsOperandMultiline(
                    node.ByKeyword,
                    node.ByExpression,
                    options,
                    indentationWalker,
                    cancellationToken
                );

            bool byBreakRequired =
                keyMultiline
                || node.GroupExpression.WillBeMultiline(options, indentationWalker, cancellationToken)
                || indentationWalker.IsMaxLineLengthExceeded(node, node, options);

            (GroupClauseSyntax result, bool groupedChanged) =
                node.ReformatBoundaries(
                    [node.GroupKeyword, node.GroupExpression],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool byChanged) =
                result.ReformatBoundaries(
                    [result.GroupExpression, result.ByKeyword],
                    BoundaryLayout.Structural(indentCount + 1, byBreakRequired),
                    options,
                    newLine,
                    cancellationToken
                );

            uint keyIndentCount =
                result.ByKeyword.IsLeading(cancellationToken)
                    ? indentCount + 2
                    : indentCount + 1;

            // A key that keeps the moved by line overlong reduces there, so it starts below by now rather than when
            // the clause reconciles after the key has formatted at its old baseline.
            bool keyStartsBelowBy =
                keyMultiline
                || (
                    byBreakRequired
                    && indentationWalker.IsMaxLineLengthExceeded(node, result, result.ByKeyword, options)
                    && node.ByExpression.WillBeMultiline(options, indentationWalker, cancellationToken)
                );

            (result, bool keyChanged) =
                result.ReformatBoundaries(
                    [result.ByKeyword, result.ByExpression],
                    BoundaryLayout.Structural(keyIndentCount, keyStartsBelowBy),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, groupedChanged || byChanged || keyChanged);
        }

        /// <summary>
        /// Predicts whether this clause will be multiline after formatting: it is multiline now or either
        /// expression will be.
        /// </summary>
        /// <example><c>group item by item % 2</c>: false.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.GroupExpression.WillBeMultiline(options, indentationWalker, cancellationToken)
            || node.ByExpression.WillBeMultiline(options, indentationWalker, cancellationToken);
    }

    extension(GroupClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this group clause's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// group  item  by  item
        /// // After:
        /// group item by item
        /// ]]></code></example>
        internal (GroupClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this group clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.GroupKeyword) => InlineSeparator.Space,
                _ when left.Is(node.GroupExpression) => InlineSeparator.Space,
                _ when left.Is(node.ByKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}

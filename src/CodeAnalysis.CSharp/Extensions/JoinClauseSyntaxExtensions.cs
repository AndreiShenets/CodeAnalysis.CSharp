using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class JoinClauseSyntaxExtensions
{
    extension(JoinClauseSyntax node)
    {
        /// <summary>
        /// Chops this join: <c>on</c> always starts its own line at the clause baseline + 1, and an <c>into</c> at the
        /// clause baseline. Then, right to left: the <c>equals</c> part moves below its <c>on</c> line, one level
        /// past it, when its key will be multiline or the <c>on</c> line is overlong; the <c>in</c> part moves to the
        /// clause baseline + 1 when its source will be multiline or the <c>join</c> line is overlong. A multiline
        /// source or key starts below its keyword, one level past that keyword's line. Other separated parts keep
        /// their line one level past the line they follow; structural gaps go; breaks are never joined.
        /// </summary>
        /// <example>With max_line_length = 50, at baseline 3:
        /// <code>
        /// // Before:
        /// join order in orderHistory on customer + 1000 equals order + 100
        /// // After:
        /// join order in orderHistory
        ///     on customer + 1000
        ///         equals order + 100
        /// </code>
        /// At default width, <c>join pair in items on item equals pair into pairs</c> becomes
        /// <c>join pair in items</c>, <c>on item equals pair</c> one level in, and <c>into pairs</c> at the clause
        /// baseline.
        /// </example>
        internal (JoinClauseSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            bool sourceMultiline =
                node.IsOperandMultiline(
                    node.InKeyword,
                    node.InExpression,
                    options,
                    indentationWalker,
                    cancellationToken
                );

            bool keyMultiline =
                node.IsOperandMultiline(
                    node.EqualsKeyword,
                    node.RightExpression,
                    options,
                    indentationWalker,
                    cancellationToken
                );

            (JoinClauseSyntax result, bool headChanged) =
                node.ReformatBoundaries(
                    node.Type is { } type
                        ? [node.JoinKeyword, type, node.Identifier]
                        : [node.JoinKeyword, node.Identifier],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool onChanged) =
                result.ReformatBoundaries(
                    [result.InExpression, result.OnKeyword],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            bool intoChanged = false;

            if (result.Into is { } into)
            {
                (result, intoChanged) =
                    result.ReformatBoundaries(
                        [result.RightExpression, into],
                        BoundaryLayout.Structural(indentCount, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            (result, bool leftChanged) =
                result.ReformatBoundaries(
                    [result.OnKeyword, result.LeftExpression],
                    BoundaryLayout.Structural(indentCount + 2, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            bool equalsBreakRequired =
                keyMultiline
                || indentationWalker.IsMaxLineLengthExceeded(node, result, result.OnKeyword, options);

            (result, bool equalsChanged) =
                result.ReformatBoundaries(
                    [result.LeftExpression, result.EqualsKeyword],
                    BoundaryLayout.Structural(indentCount + 2, equalsBreakRequired),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool keyChanged) =
                result.ReformatBoundaries(
                    [result.EqualsKeyword, result.RightExpression],
                    BoundaryLayout.Structural(
                        result.EqualsKeyword.IsLeading(cancellationToken)
                            ? indentCount + 3
                            : indentCount + 2,
                        keyMultiline
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            bool inBreakRequired =
                sourceMultiline
                || indentationWalker.IsMaxLineLengthExceeded(node, result, options);

            (result, bool inChanged) =
                result.ReformatBoundaries(
                    [result.Identifier, result.InKeyword],
                    BoundaryLayout.Structural(indentCount + 1, inBreakRequired),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool sourceChanged) =
                result.ReformatBoundaries(
                    [result.InKeyword, result.InExpression],
                    BoundaryLayout.Structural(
                        result.InKeyword.IsLeading(cancellationToken)
                            ? indentCount + 2
                            : indentCount + 1,
                        sourceMultiline
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            return (
                result,
                headChanged
                || onChanged
                || intoChanged
                || leftChanged
                || equalsChanged
                || keyChanged
                || inChanged
                || sourceChanged
            );
        }
    }

    extension(JoinClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this join clause's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// join  pair  in  items  on  item  equals  pair  into pairs
        /// // After:
        /// join pair in items on item equals pair into pairs
        /// ]]></code></example>
        internal (JoinClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this join clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.JoinKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Identifier) => InlineSeparator.Space,
                _ when left.Is(node.InKeyword) => InlineSeparator.Space,
                _ when left.Is(node.OnKeyword) => InlineSeparator.Space,
                _ when left.Is(node.LeftExpression) => InlineSeparator.Space,
                _ when left.Is(node.EqualsKeyword) => InlineSeparator.Space,
                _ when left.Is(node.InExpression) => InlineSeparator.Space,
                _ when left.Is(node.RightExpression) => InlineSeparator.Space,
                _ when left.Is(node.Type) => InlineSeparator.Space,
                _ => null
            };
    }
}

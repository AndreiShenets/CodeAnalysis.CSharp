using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class LetClauseSyntaxExtensions
{
    extension(LetClauseSyntax node)
    {
        /// <summary>
        /// Places this clause's parts by the common equals rules. An equals alone on its line joins the name with
        /// one space, or its value when protective trivia guards the name. After a trailing equals, a multiline
        /// value or an overlong <c>let</c> line moves the value below it, one level past the clause baseline. A
        /// leading equals keeps its value beside it at the clause baseline + 1. Separated parts lose structural
        /// gaps; the value's interior stays with its owner.
        /// </summary>
        /// <example>At default options, with the clause at baseline 3:
        /// <code>
        /// // Before:
        /// let doubled
        ///     =
        ///         item * 2
        /// let text = @"first
        /// second"
        /// // After:
        /// let doubled =
        ///     item * 2
        /// let text =
        ///     @"first
        /// second"
        /// </code>
        /// <c>let doubled</c> above <c>= item * 2</c> one level in is unchanged.
        /// </example>
        internal (LetClauseSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            (LetClauseSyntax result, bool joined) = node.JoinLoneEquals(cancellationToken);

            (result, bool nameChanged) =
                result.ReformatBoundaries(
                    [result.LetKeyword, result.Identifier],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool equalsChanged) =
                result.ReformatBoundaries(
                    [result.Identifier, result.EqualsToken],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            bool equalsLeading = result.EqualsToken.IsLeading(cancellationToken);

            bool valueBreakRequired =
                !equalsLeading
                && (
                    node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken)
                    || indentationWalker.IsMaxLineLengthExceeded(node, result, options)
                );

            (result, bool valueChanged) =
                result.ReformatBoundaries(
                    [result.EqualsToken, result.Expression],
                    BoundaryLayout.Structural(
                        equalsLeading
                            ? indentCount + 2
                            : indentCount + 1,
                        valueBreakRequired
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, joined || nameChanged || equalsChanged || valueChanged);
        }

        /// <summary>
        /// Predicts whether this clause will be multiline after formatting: it is multiline now or its value will
        /// be.
        /// </summary>
        /// <example><c>let doubled = item * 2</c>: false.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
            || node.Expression.WillBeMultiline(options, indentationWalker, cancellationToken);

        /// <summary>
        /// Joins an equals alone on its line to the name with one space at a whitespace-only boundary, otherwise
        /// to its value. An equals sharing a line with its value, or guarded on both sides, is unchanged.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// let doubled
        ///     =
        ///         item * 2
        /// let tripled // keep
        ///     =
        ///         item * 3
        /// // After:
        /// let doubled =
        ///         item * 2
        /// let tripled // keep
        ///     = item * 3
        /// </code></example>
        private (LetClauseSyntax Node, bool Changed) JoinLoneEquals(CancellationToken cancellationToken)
        {
            SyntaxToken equalsToken = node.EqualsToken;
            SyntaxToken valueStart = node.Expression.GetFirstToken();

            if (node.IsInline(equalsToken, valueStart, cancellationToken)
                || node.IsInline(node.Identifier, equalsToken, cancellationToken)
            )
            {
                return (node, false);
            }

            SyntaxTriviaList space = SyntaxFactory.TriviaList(SyntaxFactory.Space);

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                node.Identifier.JoinWhitespaceOnlyBoundary(equalsToken, space, cancellationToken);

            if (joined)
            {
                return (
                    node.ReplaceTokens(
                        [node.Identifier, equalsToken],
                        (original, _) =>
                            original == equalsToken
                                ? original.WithLeadingTrivia(leading)
                                : original.WithTrailingTrivia(trailing)
                    ),
                    true
                );
            }

            (trailing, leading, joined) =
                equalsToken.JoinWhitespaceOnlyBoundary(node.Expression, space, cancellationToken);

            return joined
                ? (
                    node.ReplaceTokens(
                        [equalsToken, valueStart],
                        (original, _) =>
                            original == equalsToken
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                )
                : (node, false);
        }

        private bool IsInline(SyntaxToken first, SyntaxToken second, CancellationToken cancellationToken) =>
            first.Span.ConnectsOnTheSameLineWith(second.Span, node.SyntaxTree, cancellationToken);
    }

    extension(LetClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this let clause's own parts to the separators of Roslyn's default C# formatter.
        /// Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// let  @copy  =  item
        /// // After:
        /// let @copy = item
        /// ]]></code></example>
        internal (LetClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this let clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.LetKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Identifier) => InlineSeparator.Space,
                _ when left.Is(node.EqualsToken) => InlineSeparator.Space,
                _ => null
            };
    }
}

using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class RecursivePatternSyntaxExtensions
{
    extension(RecursivePatternSyntax node)
    {
        /// <summary>
        /// Formats the boundaries between a recursive pattern's type, positional clause, property clause and
        /// designation at the pattern baseline B. A whitespace-only break joins the type to <c>(</c> without a
        /// separator, and the type or positional clause to <c>{</c> with one space. Protective trivia keeps a
        /// clause below at B + 1. A separated designation keeps its break at B + 1. Gaps are removed. Clause
        /// interiors stay with their owners.
        /// </summary>
        /// <example>At baseline 3 with four-space indentation:
        /// <code>
        /// // Before:
        ///             Point
        ///             (1, _)
        ///             { Y: 2 }
        ///
        ///             point
        /// // After:
        ///             Point(1, _) { Y: 2 }
        ///                 point
        /// // Before and after (unchanged: the comment protects the break):
        ///             Point // keep
        ///                 { X: 4 }
        /// </code></example>
        internal (RecursivePatternSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            BoundaryLayout layout = BoundaryLayout.Structural(indentCount + 1, breakRequired: false);

            RecursivePatternSyntax result = node;
            bool changed = false;

            if (result.Type is { } type && result.PositionalPatternClause is { } positional)
            {
                (result, bool joined) = result.JoinBoundary(type, positional, default, cancellationToken);

                (result, bool placed) =
                    result.ReformatBoundaries(
                        [(SyntaxNodeOrToken)result.Type!, result.PositionalPatternClause!],
                        layout,
                        options,
                        newLine,
                        cancellationToken
                    );

                changed |= joined || placed;
            }

            if (result.PropertyPatternClause is { } property
                && result.GetPartBefore(property) is { } beforeProperty
            )
            {
                (result, bool joined) =
                    result.JoinBoundary(
                        beforeProperty,
                        property,
                        SyntaxFactory.TriviaList(SyntaxFactory.Space),
                        cancellationToken
                    );

                (result, bool placed) =
                    result.ReformatBoundaries(
                        [
                            (SyntaxNodeOrToken)result.GetPartBefore(result.PropertyPatternClause!)!,
                            result.PropertyPatternClause!
                        ],
                        layout,
                        options,
                        newLine,
                        cancellationToken
                    );

                changed |= joined || placed;
            }

            if (result.Designation is { } designation
                && result.GetPartBefore(designation) is { } beforeDesignation
            )
            {
                (result, bool placed) =
                    result.ReformatBoundaries(
                        [(SyntaxNodeOrToken)beforeDesignation, designation],
                        layout,
                        options,
                        newLine,
                        cancellationToken
                    );

                changed |= placed;
            }

            return (result, changed);
        }

        /// <summary>
        /// Predicts whether this pattern will be multiline after its own formatting: a clause is or will be
        /// multiline, the type will be multiline, or a break stays because protective trivia guards it or it separates
        /// the designation. Whitespace-only clause breaks join. Read-only.
        /// </summary>
        /// <example>
        /// <c>Point { X: 1000000000000000000, Y: -2000000000000000000 }</c> returns true; <c>Point</c> above
        /// <c>{ X: 1 }</c> returns false (the break joins).
        /// </example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.Type?.WillBeMultiline(options, indentationWalker, cancellationToken) == true
            || node.PositionalPatternClause?.WillBeMultiline(options, indentationWalker, cancellationToken) == true
            || node.PropertyPatternClause?.WillBeMultiline(options, indentationWalker, cancellationToken) == true
            || node.KeepsBreakBefore(node.PositionalPatternClause, cancellationToken)
            || node.KeepsBreakBefore(node.PropertyPatternClause, cancellationToken)
            || (
                node.Designation is { } designation
                && node.GetPartBefore(designation) is { } beforeDesignation
                && !beforeDesignation.GetLastToken()
                    .Span
                    .ConnectsOnTheSameLineWith(designation.GetFirstToken().Span, node.SyntaxTree, cancellationToken)
            );

        /// <summary>
        /// Joins a whitespace-only break between two adjacent parts with the supplied separator; protective trivia
        /// keeps the break.
        /// </summary>
        /// <example>With an empty separator, <c>Point</c> above <c>(1, 1)</c> becomes <c>Point(1, 1)</c>.</example>
        private (RecursivePatternSyntax Node, bool Changed) JoinBoundary(
            SyntaxNode previous,
            SyntaxNode following,
            SyntaxTriviaList separator,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken previousEnd = previous.GetLastToken();
            SyntaxToken followingStart = following.GetFirstToken();

            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                previousEnd.JoinWhitespaceOnlyBoundary(following, separator, cancellationToken);

            return joined
                ? (
                    node.ReplaceTokens(
                        [previousEnd, followingStart],
                        (original, _) =>
                            original == previousEnd
                                ? original.WithTrailingTrivia(trailing)
                                : original.WithLeadingTrivia(leading)
                    ),
                    true
                )
                : (node, false);
        }

        /// <summary>Tests whether protective trivia keeps a clause on its own line below the part before it.</summary>
        /// <example>
        /// <c>Point // keep</c> above <c>{ X: 4 }</c> returns true; <c>Point</c> above <c>{ X: 4 }</c> returns false.
        /// </example>
        private bool KeepsBreakBefore(SyntaxNode? clause, CancellationToken cancellationToken)
        {
            if (clause is null || node.GetPartBefore(clause) is not { } previous)
            {
                return false;
            }

            SyntaxToken previousEnd = previous.GetLastToken();

            if (previousEnd.Span.ConnectsOnTheSameLineWith(
                    clause.GetFirstToken().Span,
                    node.SyntaxTree,
                    cancellationToken
                )
            )
            {
                return false;
            }

            (_, _, bool joinable) = previousEnd.JoinWhitespaceOnlyBoundary(clause, default, cancellationToken);

            return !joinable;
        }

        /// <summary>Returns the direct part that precedes a child of this pattern, or null for the first part.</summary>
        /// <example>For <c>Point(1, _) { Y: 2 } p</c> and the designation, returns the property clause.</example>
        private SyntaxNode? GetPartBefore(SyntaxNode child)
        {
            SyntaxNode? previous = null;

            foreach (SyntaxNode part in node.ChildNodes())
            {
                if (part == child)
                {
                    return previous;
                }

                previous = part;
            }

            return null;
        }
    }

    extension(RecursivePatternSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this recursive pattern's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// Point (3, _)  { Y: 3 }  point
        /// // After:
        /// Point(3, _) { Y: 3 } point
        /// ]]></code></example>
        internal (RecursivePatternSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this recursive pattern's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.PositionalPatternClause) => InlineSeparator.Space,
                _ when left.Is(node.PropertyPatternClause) => InlineSeparator.Space,
                _ when right.Is(node.PropertyPatternClause) => InlineSeparator.Space,
                _ when right.Is(node.PositionalPatternClause) => InlineSeparator.None,
                _ => null
            };
    }
}

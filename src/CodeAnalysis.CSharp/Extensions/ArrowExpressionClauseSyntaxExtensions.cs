using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ArrowExpressionClauseSyntaxExtensions
{
    extension(ArrowExpressionClauseSyntax clause)
    {
        /// <summary>
        /// Formats only the arrow/expression boundary after the host establishes clause placement.
        /// Joins a leading arrow across whitespace, supplies missing inline separation, and normalizes
        /// expression starts before checking multiline shape and full-line width in the current context.
        /// Child interiors and both host-owned exterior boundaries remain unchanged.
        /// </summary>
        /// <example>With default indentation and max_line_length = 16:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     int M() =&gt; 0;
        /// }
        /// // After:
        /// class C
        /// {
        ///     int M() =&gt;
        ///         0;
        /// }
        /// // Before and after (unchanged: an authored leading arrow retains its inline expression):
        /// class C
        /// {
        ///     int M()
        ///         =&gt; 123456789;
        /// }
        /// </code></example>
        internal (ArrowExpressionClauseSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool leadingArrow = indentationWalker.IsLeading(clause);
            uint continuationIndentCount = indentationWalker.GetIndentCount(clause) + (leadingArrow ? 0u : 1u);

            (ArrowExpressionClauseSyntax result, bool changed) =
                clause.Reformat(options, continuationIndentCount, leadingArrow, false, newLine, cancellationToken);

            (result, bool spacingChanged) = result.EnsureExpressionSeparation();

            bool expanded = false;

            if (!leadingArrow
                && (
                    // A break inside the expression that its owner will join does not count.
                    !result.ArrowToken.Span.ConnectsOnTheSameLineWith(
                        result.Expression.GetFirstToken().Span,
                        result.SyntaxTree,
                        cancellationToken
                    )
                    || clause.Expression.WillBeMultiline(options, indentationWalker, cancellationToken)
                    || indentationWalker.IsMaxLineLengthExceeded(clause, result, options)
                )
            )
            {
                (result, expanded) =
                    result.Reformat(options, continuationIndentCount, false, true, newLine, cancellationToken);

            }

            return (result, changed || spacingChanged || expanded);
        }

        /// <summary>
        /// Inserts one space only when no trivia separates the arrow and expression.
        /// Existing whitespace and all other trivia are preserved; this does not normalize spacing before the arrow.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// int P =&gt;0;
        /// // After:
        /// int P =&gt; 0;
        /// // Before and after (unchanged: a comment protects the boundary):
        /// int P =&gt;/* value */0;
        /// // Before and after (unchanged: existing whitespace is retained):
        /// int P =&gt;  0;
        /// </code></example>
        private (ArrowExpressionClauseSyntax Node, bool Changed) EnsureExpressionSeparation() =>
            clause.ArrowToken.HasTrailingTrivia || clause.Expression.HasLeadingTrivia
                ? (clause, false)
                : (clause.WithArrowToken(clause.ArrowToken.WithTrailingTrivia(SyntaxFactory.Space)), true);

        /// <summary>
        /// Joins a line-leading expression to its arrow with one space when only whitespace separates them.
        /// Leaves inline spacing and comment/directive barriers unchanged; the caller supplies a leading-arrow clause.
        /// </summary>
        /// <example>
        /// Replacing only the clause:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     int M()
        ///         =&gt;
        ///             0;
        /// }
        /// // After (Changed = true):
        /// class C
        /// {
        ///     int M()
        ///         =&gt; 0;
        /// }
        /// </code>
        /// A comment between the arrow and expression prevents joining:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     int M()
        ///         =&gt; // Keep the explanation with the arrow.
        ///             0;
        /// }
        /// // After (unchanged, Changed = false):
        /// class C
        /// {
        ///     int M()
        ///         =&gt; // Keep the explanation with the arrow.
        ///             0;
        /// }
        /// </code>
        /// </example>
        private (ArrowExpressionClauseSyntax Node, bool Changed) JoinExpression(CancellationToken cancellationToken)
        {
            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                clause.ArrowToken.JoinWhitespaceOnlyBoundary(
                    clause.Expression,
                    SyntaxFactory.TriviaList(SyntaxFactory.Space),
                    cancellationToken
                );

            return changed
                ? (
                    Node:
                        clause.Update(
                            clause.ArrowToken.WithTrailingTrivia(trailing),
                            clause.Expression.WithLeadingTrivia(leading)
                        ),
                    Changed: true
                )
                : (Node: clause, Changed: false);
        }

        /// <summary>
        /// Applies the clause's leading-trivia side of the header/arrow boundary at the supplied continuation level.
        /// The host applies the header's trailing side; expression placement within the clause is unchanged.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>continuationIndentCount = 2</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     int M()
        /// =&gt; 0;
        /// }
        /// // After (Changed = true):
        /// class C
        /// {
        ///     int M()
        ///         =&gt; 0;
        /// }
        /// </code>
        /// </example>
        internal (ArrowExpressionClauseSyntax Node, bool Changed) ReformatPlacement(
            FormattingOptions options,
            uint continuationIndentCount,
            bool newLineRequired,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (_, _, SyntaxTriviaList leadingTrivia, bool changed) =
                clause.ArrowToken.GetPreviousToken()
                    .ReformatBoundaryTrivia(
                        clause,
                        BoundaryLayout.Structural(indentCount: continuationIndentCount, breakRequired: newLineRequired),
                        options,
                        newLine,
                        cancellationToken
                    );

            return changed ? (clause.WithLeadingTrivia(leadingTrivia), true) : (clause, false);
        }

        /// <summary>
        /// Normalizes the arrow/expression boundary while preserving the expression's interior.
        /// A leading arrow joins across whitespace only; a required break after a trailing arrow uses the continuation level.
        /// </summary>
        /// <example>
        /// Four-space indentation, <c>continuationIndentCount = 2</c>,
        /// <c>leadingArrowToken = false</c>, and <c>newLineRequired = true</c>:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     int M() =&gt; 0;
        /// }
        /// // After replacing the clause (Changed = true):
        /// class C
        /// {
        ///     int M() =&gt;
        ///         0;
        /// }
        /// </code>
        /// </example>
        internal (ArrowExpressionClauseSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint continuationIndentCount,
            bool leadingArrowToken,
            bool newLineRequired,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool expressionJoined = false;

            if (leadingArrowToken)
            {
                (clause, expressionJoined) = clause.JoinExpression(cancellationToken);
            }

            (SyntaxTriviaList trailingTrivia, bool trailingChanged, SyntaxTriviaList leadingTrivia, bool leadingChanged) =
                clause.ArrowToken.ReformatBoundaryTrivia(
                    clause.Expression,
                    // A barrier keeps a separated expression nested below a leading arrow.
                    // Inline whitespace is unaffected by this indentation.
                    BoundaryLayout.Structural(
                        indentCount: continuationIndentCount + (leadingArrowToken ? 1u : 0u),
                        breakRequired: newLineRequired && !leadingArrowToken
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            if (trailingChanged)
            {
                clause = clause.WithArrowToken(clause.ArrowToken.WithTrailingTrivia(trailingTrivia));
            }

            if (leadingChanged)
            {
                clause = clause.WithExpression(clause.Expression.WithLeadingTrivia(leadingTrivia));
            }

            return (clause, expressionJoined || trailingChanged || leadingChanged);
        }
    }

    extension(ArrowExpressionClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this arrow expression clause's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// =>  0
        /// // After:
        /// => 0
        /// ]]></code></example>
        internal (ArrowExpressionClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this arrow expression clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.ArrowToken) => InlineSeparator.Space,
                _ => null
            };
    }
}

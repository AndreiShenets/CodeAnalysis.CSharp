using System.Linq;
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
        /// Joins a line-leading expression to its arrow with one space when only whitespace separates them.
        /// Leaves inline spacing and comment/directive barriers unchanged; the caller decides whether joining is allowed.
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
            if (!clause.Expression.IsLeading(cancellationToken)
                || !clause.ArrowToken.TrailingTrivia.Concat(clause.Expression.GetLeadingTrivia())
                    .All(static trivia => trivia.Kind() is SyntaxKind.WhitespaceTrivia or SyntaxKind.EndOfLineTrivia))
            {
                return (clause, false);
            }

            // Only a newly joined boundary gets one space. Comments/directives block joining,
            // and an already-inline boundary retains its authored horizontal whitespace.
            return (
                clause.Update(
                    clause.ArrowToken.WithTrailingTrivia(SyntaxFactory.Space),
                    clause.Expression.WithoutLeadingTrivia()
                ),
                true
            );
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
                clause.ArrowToken.GetPreviousToken().ReformatBoundaryTrivia(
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
        /// A leading arrow permits whitespace-only joining when enabled by the caller; a required break after a trailing arrow uses the continuation level.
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
            CancellationToken cancellationToken,
            bool allowJoining = true
        )
        {
            bool expressionJoined = false;

            if (leadingArrowToken && allowJoining)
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
}

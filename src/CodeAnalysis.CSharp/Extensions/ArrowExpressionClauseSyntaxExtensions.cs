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
                    options,
                    continuationIndentCount,
                    newLineRequired,
                    newLine,
                    cancellationToken
                );

            return changed ? (clause.WithLeadingTrivia(leadingTrivia), true) : (clause, false);
        }

        internal (ArrowExpressionClauseSyntax Node, bool Changed) EnsureExpressionOnNewLine(
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (clause.Expression.IsLeading(cancellationToken))
            {
                return (clause, false);
            }

            if (clause.Expression.HasLeadingTrivia)
            {
                SyntaxTriviaList leadingTrivia =
                    clause.Expression.GetLeadingTrivia().EnsureEndsWithEndOfLineTrivia(newLine, out bool changed);

                return changed
                    ? (clause.WithExpression(clause.Expression.WithLeadingTrivia(leadingTrivia)), true)
                    : (clause, false);
            }

            SyntaxTriviaList trailingTrivia =
                clause.ArrowToken.TrailingTrivia.EnsureEndsWithEndOfLineTrivia(newLine, out bool arrowChanged);

            return arrowChanged
                ? (clause.WithArrowToken(clause.ArrowToken.WithTrailingTrivia(trailingTrivia)), true)
                : (clause, false);
        }

        internal (ArrowExpressionClauseSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint continuationIndentCount,
            bool leadingArrowToken,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxTriviaList arrowTrivia = clause.ArrowToken.TrailingTrivia;
            SyntaxTrivia[] inlineTrivia =
                arrowTrivia.TakeWhile(static trivia => !trivia.IsKind(SyntaxKind.EndOfLineTrivia)).ToArray();

            bool relocateComment =
                leadingArrowToken
                && inlineTrivia.All(static trivia => trivia.Kind() is SyntaxKind.WhitespaceTrivia or SyntaxKind.MultiLineCommentTrivia)
                && inlineTrivia.Any(trivia =>
                    trivia.IsKind(SyntaxKind.MultiLineCommentTrivia)
                    && trivia.FullSpan.IsMultiline(clause.SyntaxTree, cancellationToken));

            if (relocateComment)
            {
                // Only inline multiline comments move before a leading arrow. Standalone comments,
                // line comments and directives keep their order after it and prevent joining.
                SyntaxTriviaList comments = SyntaxFactory.TriviaList(inlineTrivia);
                SyntaxTriviaList remainingTrivia =
                    SyntaxFactory.TriviaList(newLine).AddRange(arrowTrivia.Skip(inlineTrivia.Length));

                clause =
                    clause.WithArrowToken(
                        clause.ArrowToken
                            .WithLeadingTrivia(clause.ArrowToken.LeadingTrivia.ConcatTrivia(comments, newLine))
                            .WithTrailingTrivia(remainingTrivia)
                    );
            }

            bool expressionJoined = false;

            if (leadingArrowToken)
            {
                (clause, expressionJoined) = clause.JoinExpression(cancellationToken);
            }

            (SyntaxTriviaList trailingTrivia, bool trailingChanged, SyntaxTriviaList leadingTrivia, bool leadingChanged) =
                clause.ArrowToken.ReformatBoundaryTrivia(
                    clause.Expression,
                    options,
                    // A barrier keeps a separated expression nested below a leading arrow.
                    // Inline whitespace is unaffected by this indentation.
                    continuationIndentCount + (leadingArrowToken ? 1u : 0u),
                    newLineRequired: false,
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

            return (clause, relocateComment || expressionJoined || trailingChanged || leadingChanged);
        }
    }
}

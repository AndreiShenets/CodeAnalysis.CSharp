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
            bool changed = false;

            if (leadingArrowToken)
            {
                if (clause.ArrowToken.HasTrailingTrivia)
                {
                    SyntaxTriviaList arrowTrailingTrivia = clause.ArrowToken.TrailingTrivia;

                    if (arrowTrailingTrivia.Count > 1
                        || !arrowTrailingTrivia[0].IsKind(SyntaxKind.WhitespaceTrivia)
                        || arrowTrailingTrivia[0].ToFullString() != " ")
                    {
                        clause =
                            clause.WithArrowToken(
                                clause.ArrowToken
                                    .WithLeadingTrivia(
                                        SyntaxFactory.TriviaList(
                                            clause.ArrowToken.LeadingTrivia.ConcatTrivia(arrowTrailingTrivia, newLine)
                                        )
                                    )
                                    .WithTrailingTrivia(SyntaxFactory.TriviaList(SyntaxFactory.Whitespace(" ")))
                            );

                        changed = true;
                    }
                }
                else
                {
                    clause =
                        clause.WithArrowToken(
                            clause.ArrowToken.WithTrailingTrivia(SyntaxFactory.TriviaList(SyntaxFactory.Whitespace(" ")))
                        );

                    changed = true;
                }

                if (clause.Expression.HasLeadingTrivia)
                {
                    SyntaxTriviaList expressionLeadingTrivia = clause.Expression.GetLeadingTrivia();

                    if (expressionLeadingTrivia.Count > 1
                        || !expressionLeadingTrivia[0].IsKind(SyntaxKind.WhitespaceTrivia)
                        || expressionLeadingTrivia[0].ToFullString() != " ")
                    {
                        clause =
                            clause.Update(
                                clause.ArrowToken.WithLeadingTrivia(
                                    SyntaxFactory.TriviaList(
                                        clause.ArrowToken.LeadingTrivia.ConcatTrivia(expressionLeadingTrivia, newLine)
                                    )
                                ),
                                clause.Expression.WithoutLeadingTrivia()
                            );

                        changed = true;
                    }
                }

                (SyntaxTriviaList leadingTrivia, bool triviaChanged) =
                    clause.ArrowToken.ReformatLeadingTrivia(options, continuationIndentCount, newLine, cancellationToken);

                if (triviaChanged)
                {
                    clause = clause.WithArrowToken(clause.ArrowToken.WithLeadingTrivia(leadingTrivia));
                    changed = true;
                }
            }
            else if (clause.Expression.IsLeading(cancellationToken))
            {
                (SyntaxTriviaList leadingTrivia, bool triviaChanged) =
                    clause.Expression.ReformatLeadingTrivia(options, continuationIndentCount, newLine, cancellationToken);

                if (triviaChanged)
                {
                    clause = clause.WithExpression(clause.Expression.WithLeadingTrivia(leadingTrivia));
                    changed = true;
                }
            }

            return (clause, changed);
        }
    }
}

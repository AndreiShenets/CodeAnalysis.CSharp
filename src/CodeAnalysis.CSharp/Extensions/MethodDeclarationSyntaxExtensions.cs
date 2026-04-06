using System;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

public static class MethodDeclarationSyntaxExtensions
{
    extension(MethodDeclarationSyntax node)
    {
        public (MethodDeclarationSyntax Node, bool Changed) EnsureBodyOnNewLine(SyntaxTrivia newLine, CancellationToken cancellationToken)
        {
            BlockSyntax body = node.Body ?? throw new InvalidOperationException();

            bool nodeChanged = false;

            // Ensuring open brace is on a new line
            if (!body.OpenBraceToken.IsLeading(cancellationToken))
            {
                if (body.OpenBraceToken.HasLeadingTrivia)
                {
                    SyntaxTriviaList newLeadingTrivia =
                        body.OpenBraceToken.LeadingTrivia.EnsureEndsWithEndOfLineTrivia(newLine, out bool changed);

                    if (changed)
                    {
                        nodeChanged = true;
                        node =
                            node.WithBody(
                                body.WithOpenBraceToken(
                                    body.OpenBraceToken.WithLeadingTrivia(
                                        newLeadingTrivia
                                    )
                                )
                            );
                    }
                }
                else
                {
                    TypeParameterConstraintClauseSyntax? lastConstraintClause = node.ConstraintClauses.LastOrDefault();
                    TypeParameterConstraintSyntax? lastConstraint = lastConstraintClause?.Constraints.LastOrDefault();
                    if (lastConstraintClause is not null && lastConstraint is not null)
                    {
                        SyntaxTriviaList newTrailingTrivia =
                            lastConstraint
                                .GetTrailingTrivia()
                                .EnsureEndsWithEndOfLineTrivia(newLine, out bool changed);

                        if (changed)
                        {
                            nodeChanged = true;
                            node =
                                node.WithConstraintClauses(
                                    node.ConstraintClauses.Replace(
                                        lastConstraintClause,
                                        lastConstraintClause.WithConstraints(
                                            lastConstraintClause.Constraints.Replace(
                                                lastConstraint,
                                                lastConstraint.WithTrailingTrivia(newTrailingTrivia)
                                            )
                                        )
                                    )
                                );
                        }
                    }
                    else
                    {
                        SyntaxTriviaList newTrailingTrivia =
                            node.ParameterList
                                .GetTrailingTrivia()
                                .EnsureEndsWithEndOfLineTrivia(newLine, out bool changed);

                        if (changed)
                        {
                            nodeChanged = true;
                            node =
                                node.WithParameterList(
                                    node.ParameterList.WithTrailingTrivia(
                                        newTrailingTrivia
                                    )
                                );
                        }
                    }
                }
            }

            body = node.Body ?? throw new InvalidOperationException();

            // Ensuring closing brace on a new line
            if (!body.CloseBraceToken.IsLeading(cancellationToken))
            {
                if (body.CloseBraceToken.HasLeadingTrivia)
                {
                    SyntaxTriviaList newLeadingTrivia =
                        body.CloseBraceToken.LeadingTrivia.EnsureEndsWithEndOfLineTrivia(newLine, out bool changed);

                    if (changed)
                    {
                        nodeChanged = true;
                        node =
                            node.WithBody(
                                body.WithCloseBraceToken(
                                    body.CloseBraceToken.WithLeadingTrivia(
                                        newLeadingTrivia
                                    )
                                )
                            );
                    }
                }
                else
                {
                    if (body.ChildNodes().Any())
                    {
                        SyntaxNode lastNode = body.ChildNodes().Last();
                        SyntaxTriviaList newTrailingTrivia =
                            lastNode.GetTrailingTrivia().EnsureEndsWithEndOfLineTrivia(newLine, out bool changed);

                        if (changed)
                        {
                            nodeChanged = true;
                            node =
                                node.WithBody(
                                    body.ReplaceNode(
                                        lastNode,
                                        lastNode.WithTrailingTrivia(newTrailingTrivia)
                                    )
                                );
                        }
                    }
                    else
                    {
                        SyntaxTriviaList newTrailingTrivia =
                            body.OpenBraceToken.TrailingTrivia.EnsureEndsWithEndOfLineTrivia(newLine, out bool changed);
                        if (changed)
                        {
                            nodeChanged = true;
                            node =
                                node.WithBody(
                                    body.WithOpenBraceToken(
                                        body.OpenBraceToken.WithTrailingTrivia(newTrailingTrivia)
                                    )
                                );
                        }
                    }
                }
            }

            return (node, nodeChanged);
        }

        public (MethodDeclarationSyntax Node, bool Changed) EnsureExpressionBodyExpressionOnNewLine(
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            ArrowExpressionClauseSyntax expressionBody = node.ExpressionBody ?? throw new InvalidOperationException();

            bool nodeChanged = false;

            if (!expressionBody.Expression.IsLeading(cancellationToken))
            {
                if (expressionBody.Expression.HasLeadingTrivia)
                {
                    SyntaxTriviaList newLeadingTrivia =
                        expressionBody.Expression
                            .GetLeadingTrivia()
                            .EnsureEndsWithEndOfLineTrivia(newLine, out bool changed);

                    if (changed)
                    {
                        nodeChanged = true;
                        node =
                            node.WithExpressionBody(
                                expressionBody.WithExpression(
                                    expressionBody.Expression.WithLeadingTrivia(newLeadingTrivia)
                                )
                            );
                    }
                }
                else
                {
                    SyntaxTriviaList newTrailingTrivia =
                        expressionBody.ArrowToken
                            .TrailingTrivia
                            .EnsureEndsWithEndOfLineTrivia(newLine, out bool changed);

                    if (changed)
                    {
                        nodeChanged = true;
                        node =
                            node.WithExpressionBody(
                                expressionBody.WithArrowToken(
                                    expressionBody.ArrowToken.WithTrailingTrivia(newTrailingTrivia)
                                )
                            );
                    }
                }
            }

            return (node, nodeChanged);
        }
    }
}

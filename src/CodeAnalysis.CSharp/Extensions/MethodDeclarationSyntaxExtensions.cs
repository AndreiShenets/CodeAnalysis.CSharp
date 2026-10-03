using System;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

public static class MethodDeclarationSyntaxExtensions
{
    extension(MethodDeclarationSyntax node)
    {
        internal SyntaxToken GetFirstHeaderToken() =>
            node.Modifiers.Count > 0
                ? node.Modifiers[0]
                : node.ReturnType.GetFirstToken();

        internal bool HasMultilineHeaderOrBody(CancellationToken cancellationToken)
        {
            TextSpan span = TextSpan.FromBounds(node.GetFirstHeaderToken().SpanStart, node.Span.End);

            return span.IsMultiline(node.SyntaxTree, cancellationToken);
        }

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
                    (MethodDeclarationSyntax newNode, bool headerNodeChanged) = node.EnsureNewLineAfterHeader(newLine);
                    if (headerNodeChanged)
                    {
                        nodeChanged = true;
                        node = newNode;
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

        public (MethodDeclarationSyntax Node, bool Changed) EnsureExpressionBodyArrowOnNewLine(
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            ArrowExpressionClauseSyntax expressionBody = node.ExpressionBody ?? throw new InvalidOperationException();
            SyntaxToken arrowToken = expressionBody.ArrowToken;

            bool changesApplied = false;

            if (!arrowToken.IsLeading(cancellationToken))
            {
                (MethodDeclarationSyntax newNode, bool headerNodeChanged) = node.EnsureNewLineAfterHeader(newLine);
                if (headerNodeChanged)
                {
                    changesApplied = true;
                    node = newNode;
                }
            }

            return (node, changesApplied);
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

        /// <summary>
        /// Returns either last constraint or parameter list
        /// </summary>
        /// <returns></returns>
        public SyntaxNode GetLastHeaderSyntaxNode()
        {
            TypeParameterConstraintClauseSyntax? lastConstraintClause = node.ConstraintClauses.LastOrDefault();
            TypeParameterConstraintSyntax? lastConstraint = lastConstraintClause?.Constraints.LastOrDefault();

            if (lastConstraint is not null)
            {
                return lastConstraint;
            }

            return node.ParameterList;
        }

#pragma warning disable IDE0051 // False positive Not-Used 
        private (MethodDeclarationSyntax NewNode, bool Changed) EnsureNewLineAfterHeader(SyntaxTrivia newLine)
#pragma warning restore IDE0051
        {
            bool nodeChanged = false;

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

            return (node, nodeChanged);
        }
    }
}

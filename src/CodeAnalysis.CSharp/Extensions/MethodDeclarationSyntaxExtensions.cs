using System;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class MethodDeclarationSyntaxExtensions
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

        internal (MethodDeclarationSyntax Node, bool Changed) ReformatBodyPlacement(
            FormattingOptions options,
            uint indentCount,
            bool newLineRequired,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            BlockSyntax body = node.Body ?? throw new InvalidOperationException();
            SyntaxNode header = node.GetLastHeaderSyntaxNode();

            (SyntaxTriviaList trailingTrivia, bool changed, _, _) =
                header.GetLastToken().ReformatBoundaryTrivia(
                    body,
                    options,
                    indentCount,
                    newLineRequired,
                    newLine,
                    cancellationToken
                );

            return changed
                ? (node.ReplaceNode(header, header.WithTrailingTrivia(trailingTrivia)), true)
                : (node, false);
        }

        internal (MethodDeclarationSyntax Node, bool Changed) EnsureExpressionBodyArrowOnNewLine(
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

        internal (MethodDeclarationSyntax Node, bool Changed) EnsureExpressionBodyExpressionOnNewLine(
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            ArrowExpressionClauseSyntax expressionBody = node.ExpressionBody ?? throw new InvalidOperationException();

            (ArrowExpressionClauseSyntax newExpressionBody, bool changed) =
                expressionBody.EnsureExpressionOnNewLine(newLine, cancellationToken);

            return changed ? (node.WithExpressionBody(newExpressionBody), true) : (node, false);
        }

        /// <summary>
        /// Returns either last constraint or parameter list
        /// </summary>
        /// <returns></returns>
        internal SyntaxNode GetLastHeaderSyntaxNode()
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

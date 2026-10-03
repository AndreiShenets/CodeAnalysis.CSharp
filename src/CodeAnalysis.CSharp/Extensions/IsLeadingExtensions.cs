using System;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class IsLeadingExtensions
{
    extension(SyntaxNodeOrToken nodeOrToken)
    {
        /// <summary>
        /// Check's if there is nothing in front except whitespace trivia
        /// </summary>
        internal bool IsLeading(CancellationToken cancellationToken)
        {
            TextSpan targetSpan;

            if (nodeOrToken.HasLeadingTrivia)
            {
                SyntaxTriviaList leadingTrivia = nodeOrToken.GetLeadingTrivia();

                if (leadingTrivia.Count > 0)
                {
                    SyntaxTrivia lastTrivia = leadingTrivia.Last();

                    // Own last trivia end of line means the node is at the beginning of the line which is automatically true
                    if (lastTrivia.IsKind(SyntaxKind.EndOfLineTrivia))
                    {
                        return true;
                    }

                    if (!lastTrivia.IsKind(SyntaxKind.WhitespaceTrivia))
                    {
                        return false;
                    }

                    targetSpan = lastTrivia.FullSpan;
                }
                else
                {
                    targetSpan = nodeOrToken.Span;
                }
            }
            else
            {
                targetSpan = nodeOrToken.Span;
            }

            SyntaxTree syntaxTree =
                nodeOrToken.SyntaxTree
                ?? throw new InvalidOperationException("SyntaxNodeOrToken must have a SyntaxTree");
            FileLinePositionSpan lineSpan = syntaxTree.GetLineSpan(targetSpan, cancellationToken);

            return lineSpan.StartLinePosition.Character == 0;
        }
    }

    extension(SyntaxNode node)
    {
        /// <summary>
        /// Check's if there is nothing in front except whitespace trivia
        /// </summary>
        internal bool IsLeading(CancellationToken cancellationToken) =>
            node.AsSyntaxNodeOrToken().IsLeading(cancellationToken);
    }

    extension(SyntaxToken token)
    {
        /// <summary>
        /// Check's if there is nothing in front except whitespace trivia
        /// </summary>
        internal bool IsLeading(CancellationToken cancellationToken) =>
            token.AsSyntaxNodeOrToken().IsLeading(cancellationToken);
    }
}

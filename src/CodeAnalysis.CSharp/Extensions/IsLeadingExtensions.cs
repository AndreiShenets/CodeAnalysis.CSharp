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
        /// Checks the first token's source column and final leading trivia; an inline comment can prevent success even without preceding code.
        /// </summary>
        /// <remarks>A final leading EOL succeeds immediately; other non-whitespace final trivia fails. Otherwise the final whitespace (or token span) must start at column zero in the syntax tree.</remarks>
        /// <example><code>
        /// // true for class C: a preceding comment on its own line does not interfere.
        /// /* comment */
        ///     class C { }
        /// // false for class C: the whitespace after the inline comment is not at column zero.
        /// /* comment */ class C { }
        /// </code></example>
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
        /// Applies the node-or-token overload's final-trivia and source-column check to this node.
        /// </summary>
        internal bool IsLeading(CancellationToken cancellationToken) =>
            node.AsSyntaxNodeOrToken().IsLeading(cancellationToken);
    }

    extension(SyntaxToken token)
    {
        /// <summary>
        /// Applies the node-or-token overload's final-trivia and source-column check to this token.
        /// </summary>
        internal bool IsLeading(CancellationToken cancellationToken) =>
            token.AsSyntaxNodeOrToken().IsLeading(cancellationToken);
    }
}

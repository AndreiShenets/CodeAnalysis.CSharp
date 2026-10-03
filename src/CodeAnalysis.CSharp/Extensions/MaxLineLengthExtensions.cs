using System;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class MaxLineLengthExtensions
{
    extension(SyntaxToken token)
    {
        /// <summary>
        /// Checks if the token position exceeds maximum line length
        /// </summary>
        internal bool IsMaxLineLengthExceeded(uint maxLineLength, CancellationToken cancellationToken)
        {
            SyntaxTree syntaxTree =
                token.SyntaxTree
                ?? throw new InvalidOperationException("Token must be part of a syntax tree.");

            FileLinePositionSpan lineSpan = syntaxTree.GetLineSpan(token.Span, cancellationToken);

            return lineSpan.EndLinePosition.Character > maxLineLength;
        }
    }

    extension(SyntaxNode node)
    {
        /// <summary>
        /// Checks if the position of the node last token exceeds maximum line length
        /// </summary>
        internal bool IsMaxLineLengthExceeded(uint maxLineLength, CancellationToken cancellationToken) =>
            node.GetLastToken().IsMaxLineLengthExceeded(maxLineLength, cancellationToken);

        /// <summary>
        /// Retains the original source-line prefix when a rewritten node is detached from its host.
        /// </summary>
        internal bool IsMaxLineLengthExceeded(
            uint maxLineLength,
            SyntaxNode originalNode,
            CancellationToken cancellationToken
        )
        {
            SyntaxTree syntaxTree = node.SyntaxTree;
            FileLinePositionSpan lineSpan = syntaxTree.GetLineSpan(node.GetLastToken().Span, cancellationToken);
            long lineLength = lineSpan.EndLinePosition.Character;

            // Only the detached node's first physical line can still share its original prefix.
            if (node.Parent is null && lineSpan.EndLinePosition.Line == 0)
            {
                FileLinePositionSpan originalStart =
                    originalNode.SyntaxTree.GetLineSpan(new TextSpan(originalNode.FullSpan.Start, 0), cancellationToken);

                lineLength += originalStart.StartLinePosition.Character;
            }

            return lineLength > maxLineLength;
        }
    }
}

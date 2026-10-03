using System;
using System.Threading;
using Microsoft.CodeAnalysis;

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
    }
}

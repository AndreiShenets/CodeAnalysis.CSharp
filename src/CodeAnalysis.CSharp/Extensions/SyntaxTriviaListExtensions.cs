using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SyntaxTriviaListExtensions
{
    internal static SyntaxTriviaList AppendNewLine(this SyntaxTriviaList trailingTrivia, SyntaxTrivia newLine)
    {
        if (trailingTrivia.Any())
        {
            SyntaxTrivia lastTrivia = trailingTrivia[trailingTrivia.Count - 1];

            if (lastTrivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                return string.Equals(lastTrivia.ToFullString(), newLine.ToFullString(), StringComparison.Ordinal)
                    ? trailingTrivia
                    : trailingTrivia.Replace(lastTrivia, newLine);
            }

            if (lastTrivia.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                return trailingTrivia.Replace(lastTrivia, newLine);
            }
        }

        return SyntaxFactory.TriviaList(trailingTrivia.Append(newLine));
    }
}

using System;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SyntaxTriviaExtensions
{
    internal static bool HasSameContentAs(this SyntaxTrivia trivia, SyntaxTrivia other)
        => trivia.RawKind == other.RawKind
            && string.Equals(trivia.ToFullString(), other.ToFullString(), StringComparison.Ordinal);
}

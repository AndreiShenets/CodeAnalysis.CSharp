using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SyntaxTriviaListContentExtensions
{
    extension(SyntaxTriviaList triviaList)
    {
        internal bool ContainsDirectiveTrivia()
            => triviaList.Any(static trivia => trivia.IsDirective);

        internal bool ContainsOnlyWhitespace()
            => triviaList.All(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia));

        internal bool HasSameContentAs(SyntaxTriviaList other)
        {
            if (triviaList.Count != other.Count)
            {
                return false;
            }

            for (int index = 0; index < triviaList.Count; index++)
            {
                if (!triviaList[index].HasSameContentAs(other[index]))
                {
                    return false;
                }
            }

            return true;
        }
    }
}

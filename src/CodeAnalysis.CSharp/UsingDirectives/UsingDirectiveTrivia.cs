using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.UsingDirectives;

/// <summary>Decides which comments and blank lines belong to a using directive.</summary>
internal static class UsingDirectiveTrivia
{
    /// <summary>
    /// Finds where the part that moves or goes away with the directive starts. Everything up to the last blank line or
    /// preprocessor directive stays, and so do comments at the very top of the file.
    /// </summary>
    /// <example>
    /// <code>
    /// // Copyright          stays
    ///                       stays, FollowsBlankLine = true
    /// // For Enumerable     attached, Start is here
    /// using System.Linq;
    /// </code></example>
    internal static (int Start, bool FollowsBlankLine) GetAttachedPart(this UsingDirectiveSyntax directive)
    {
        int start = directive.FullSpan.Start;
        int lineStart = start;
        bool followsBlankLine = false;
        bool isLineBlank = true;
        bool hasDetachedContent = false;
        bool hasAttachedComment = false;

        foreach (SyntaxTrivia trivia in directive.GetLeadingTrivia())
        {
            if (trivia.IsDirective
                || (
                    trivia.IsKind(SyntaxKind.EndOfLineTrivia)
                    && isLineBlank
                )
            )
            {
                start = trivia.FullSpan.End;
                lineStart = start;
                followsBlankLine = !trivia.IsDirective;
                hasDetachedContent |= trivia.IsDirective || hasAttachedComment;
                hasAttachedComment = false;
                isLineBlank = true;
            }
            else if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                lineStart = trivia.FullSpan.End;
                isLineBlank = true;
            }
            else if (!trivia.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                hasAttachedComment = true;

                // A single-line documentation comment includes its line break.
                isLineBlank = trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia);
                lineStart = trivia.FullSpan.End;
            }
        }

        bool isTopComment =
            directive.FullSpan.Start == 0
            && hasAttachedComment
            && !hasDetachedContent;

        return isTopComment
            ? (lineStart, false)
            : (start, followsBlankLine);
    }

    /// <summary>Returns the trivia text without its whitespace-only lines.</summary>
    internal static string GetTextWithoutBlankLines(this SyntaxTriviaList triviaList)
    {
        StringBuilder text = new();
        int lineStart = 0;
        bool isLineBlank = true;

        foreach (SyntaxTrivia trivia in triviaList)
        {
            if (!trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                text.Append(trivia.ToFullString());
                isLineBlank &= trivia.IsKind(SyntaxKind.WhitespaceTrivia);

                if (trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia))
                {
                    lineStart = text.Length;
                    isLineBlank = true;
                }

                continue;
            }

            if (isLineBlank)
            {
                text.Length = lineStart;
            }
            else
            {
                text.Append(trivia.ToFullString());
            }

            lineStart = text.Length;
            isLineBlank = true;
        }

        return text.ToString();
    }

    internal static bool HasBlankLine(this SyntaxTriviaList triviaList) =>
        triviaList.GetTextWithoutBlankLines().Length
        != triviaList.FullSpan.Length;
}

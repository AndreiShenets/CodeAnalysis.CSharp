using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SyntaxTriviaExtensions
{
    extension(SyntaxTriviaList triviaList)
    {
        internal SyntaxTriviaList EnsureEndsWithEndOfLineTrivia(SyntaxTrivia newLine, out bool changed)
        {
            if (triviaList.Count > 0)
            {
                SyntaxTrivia lastTrivia = triviaList[triviaList.Count - 1];

                if (lastTrivia.IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    changed = false;
                    return triviaList;
                }
            }

            changed = true;
            return SyntaxFactory.TriviaList(triviaList.Append(newLine));
        }
    }

    extension(SyntaxNodeOrToken nodeOrToken)
    {
        internal (SyntaxTriviaList TrivialList, bool Changed) ReformatLeadingTrivia(
            string expectedIndentation,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
            => nodeOrToken.ReformatLeadingTrivia(expectedIndentation, expectedIndentation, newLine, cancellationToken);

        internal (SyntaxTriviaList TrivialList, bool Changed) ReformatLeadingTrivia(
            string expectedIndentation,
            string expectedLastIndentation,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxTriviaList triviaList = nodeOrToken.GetLeadingTrivia();
            if (triviaList.Count == 0)
            {
                return expectedLastIndentation.Length == 0
                    ? (TrivialList: default, Changed: false)
                    : (
                        TrivialList: SyntaxFactory.TriviaList(SyntaxFactory.Whitespace(expectedLastIndentation)),
                        Changed: true
                    );
            }

            SyntaxTree syntaxTree = nodeOrToken.SyntaxTree ?? throw new InvalidOperationException();

            bool changesExist = false;

            List<SyntaxTrivia> newTrivia = new(triviaList.Count + 2);

            for (int index = 0; index < triviaList.Count; index++)
            {
                SyntaxTrivia trivia = triviaList[index];

                if (trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                    // Guarantee that it is not whitespaces between comments `/* */ /* */` or `/* */ // Comment`
                    && (index == 0 || triviaList[index - 1].IsKind(SyntaxKind.EndOfLineTrivia)))
                {
                    if (trivia.Span.Length != expectedIndentation.Length)
                    {
                        newTrivia.Add(trivia);
                    }
                    else
                    {
                        // If no indentation expected, then whitespaces should be skipped
                        if (expectedIndentation.Length > 0)
                        {
                            newTrivia.Add(SyntaxFactory.Whitespace(expectedIndentation));
                        }

                        changesExist = true;
                    }

                    continue;
                }

                // The case when there were no indentation, but now they must be added
                if (expectedIndentation.Length > 0
                    && trivia.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia
                    // Guarantee that it is not second comment in `/* */ /* */` or `/* */ // Comment` case
                    && (index == 0 || triviaList[index - 1].IsKind(SyntaxKind.EndOfLineTrivia))
                )
                {
                    newTrivia.Add(SyntaxFactory.Whitespace(expectedIndentation));
                    changesExist = true;
                }

                if (trivia.IsKind(SyntaxKind.MultiLineCommentTrivia)
                    && trivia.FullSpan.IsMultiline(syntaxTree, cancellationToken))
                {
                    // When a multiline comment moves with the value, shift its internal indentation by
                    // a uniform delta so the comment body keeps the same relative shape.
                    string? result = trivia.ReformatMultilineComment(expectedIndentation, newLine);
                    if (result is not null)
                    {
                        newTrivia.Add(SyntaxFactory.Comment(result));
                        changesExist = true;
                        continue;
                    }
                }

                if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    newTrivia.Add(newLine);
                    continue;
                }

                // Potentially other types of trivia like: Directives and SingleLineCommentTrivia
                newTrivia.Add(trivia);
            }

            int lastTriviaIndex = newTrivia.Count - 1;
            SyntaxTrivia lastTrivia = newTrivia[lastTriviaIndex];

            // Force the final trivia shape into newline + expected indentation so the value starts on
            // the canonical anchor column even after comment preservation.
            if (lastTrivia.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                int preLastTriviaIndex = newTrivia.Count - 2;
                // Multiline comment followed by whitespaces, the nodeOrToken must be on a new line
                if (preLastTriviaIndex >= 0
                    && !newTrivia[preLastTriviaIndex].IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    newTrivia.Insert(newTrivia.Count - 1, newLine);
                    changesExist = true;
                }

                if (lastTrivia.Span.Length != expectedLastIndentation.Length)
                {
                    lastTriviaIndex = newTrivia.Count - 1;
                    newTrivia[lastTriviaIndex] = SyntaxFactory.Whitespace(expectedLastIndentation);
                    changesExist = true;
                }
            }
            else
            {
                if (!lastTrivia.IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    newTrivia.Add(newLine);
                    changesExist = true;
                }

                if (expectedLastIndentation.Length > 0)
                {
                    newTrivia.Add(SyntaxFactory.Whitespace(expectedLastIndentation));
                    changesExist = true;
                }
            }

            if (changesExist)
            {
                return (SyntaxFactory.TriviaList(newTrivia), true);
            }

            return (triviaList, false);
        }
    }

#pragma warning disable IDE0051 // False positive
    private static string? ReformatMultilineComment(
#pragma warning restore IDE0051
        this SyntaxTrivia trivia,
        string expectedIndentation,
        SyntaxTrivia newLine
    )
    {
        string[] lines =
            trivia.ToFullString()
                .Replace("\r\n", "\n")
                .Replace("\r", "\n")
                .Split(['\n'], StringSplitOptions.None);

        if (lines.Length <= 1)
        {
            return null;
        }

        bool changesExist = false;
        int minimumIndentation = GetMinimumIndentation(lines, 1);
        if (minimumIndentation == expectedIndentation.Length)
        {
            return null;
        }

        // Re-indent each non-empty line by the same delta so the comment block moves without
        // flattening its internal layout.
        for (int index = 1; index < lines.Length; index++)
        {
            string line = lines[index];
            if (line.Length == 0)
            {
                continue;
            }

            int endSliceLength = line.Length - minimumIndentation;
            int currentIndentationLength = line.Length - endSliceLength;
            if (currentIndentationLength == expectedIndentation.Length)
            {
                continue;
            }

            ReadOnlySpan<char> restOfLine = line.AsSpan().Slice(currentIndentationLength, endSliceLength);
            lines[index] = expectedIndentation + restOfLine.ToString();
            changesExist = true;
        }

        return changesExist ? string.Join(newLine.ToString(), lines) : null;
    }

    private static int GetMinimumIndentation(IReadOnlyList<string> lines, int startIndex)
    {
        int minimumIndentation = 0;

        for (int index = startIndex; index < lines.Count; index++)
        {
            string line = lines[index];
            if (line.Length == 0)
            {
                continue;
            }

            int currentIndentationLength = 0;
            while (currentIndentationLength < line.Length && line[currentIndentationLength] is ' ' or '\t')
            {
                currentIndentationLength++;
            }

            if (minimumIndentation == 0 || currentIndentationLength < minimumIndentation)
            {
                minimumIndentation = currentIndentationLength;
            }
        }

        return minimumIndentation;
    }
}

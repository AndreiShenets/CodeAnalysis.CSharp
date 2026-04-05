using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

// False positive IDE0051: The field is used in the string interpolation in the extension blocks
#pragma warning disable IDE0051
internal static class SyntaxTriviaExtensions
{
    extension(SyntaxTriviaList triviaList)
    {
        internal SyntaxTriviaList NormalizeLineEndings(SyntaxTrivia newLine)
        {
            List<SyntaxTrivia>? rewrittenTrivia = null;

            for (int index = 0; index < triviaList.Count; index++)
            {
                SyntaxTrivia trivia = triviaList[index];
                SyntaxTrivia updatedTrivia = trivia.IsKind(SyntaxKind.EndOfLineTrivia) ? newLine : trivia;

                if (rewrittenTrivia is null)
                {
                    // Delay allocation until the first actual difference so untouched trivia can be
                    // returned exactly as-is.
                    if (trivia.HasSameContentAs(updatedTrivia))
                    {
                        continue;
                    }

                    rewrittenTrivia = new List<SyntaxTrivia>(triviaList.Count);
                    for (int previousIndex = 0; previousIndex < index; previousIndex++)
                    {
                        rewrittenTrivia.Add(triviaList[previousIndex]);
                    }
                }

                rewrittenTrivia.Add(updatedTrivia);
            }

            return rewrittenTrivia is null
                ? triviaList
                : SyntaxFactory.TriviaList(rewrittenTrivia);
        }

        internal SyntaxTriviaList NormalizeSameLineValueLeadingTrivia(string expectedIndentation)
        {
            SyntaxTrivia whitespaceTrivia = SyntaxFactory.Whitespace(expectedIndentation);

            return triviaList.Count == 1 && triviaList[0].HasSameContentAs(whitespaceTrivia)
                ? triviaList
                : SyntaxFactory.TriviaList(whitespaceTrivia);
        }

        internal bool ContainsDirectiveTrivia()
            => triviaList.Any(static trivia => trivia.IsDirective);

        internal bool ContainsOnlyWhitespace()
            => triviaList.All(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia));

        internal SyntaxTriviaList AppendNewLine(SyntaxTrivia newLine)
        {
            if (triviaList.Count > 0)
            {
                SyntaxTrivia lastTrivia = triviaList[triviaList.Count - 1];

                if (lastTrivia.IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    return string.Equals(lastTrivia.ToFullString(), newLine.ToFullString(), StringComparison.Ordinal)
                        ? triviaList
                        : triviaList.Replace(lastTrivia, newLine);
                }

                if (lastTrivia.IsKind(SyntaxKind.WhitespaceTrivia))
                {
                    return triviaList.Replace(lastTrivia, newLine);
                }
            }

            return SyntaxFactory.TriviaList(triviaList.Append(newLine));
        }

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

    extension(SyntaxNodeOrToken node)
    {
        internal SyntaxTriviaList? ReformatLeadingTrivia(
            string expectedIndentation,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
            => node.ReformatLeadingTrivia(expectedIndentation, expectedIndentation, newLine, cancellationToken);

        internal SyntaxTriviaList? ReformatLeadingTrivia(
            string expectedIndentation,
            string expectedLastIndentation,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxTriviaList leadingTrivia = node.GetLeadingTrivia().NormalizeLineEndings(newLine);
            if (leadingTrivia.Count == 0)
            {
                return expectedLastIndentation.Length == 0
                    ? null
                    : SyntaxFactory.TriviaList(SyntaxFactory.Whitespace(expectedLastIndentation));
            }

            (bool changesExist, List<SyntaxTrivia> newLeadingTrivia) =
                node.ReformatTrivia(
                    expectedIndentation,
                    expectedLastIndentation,
                    leadingTrivia,
                    newLine,
                    cancellationToken
                );

            int lastTriviaIndex = newLeadingTrivia.Count - 1;
            SyntaxTrivia lastTrivia = newLeadingTrivia[lastTriviaIndex];

            // Force the final trivia shape into newline + expected indentation so the value starts on
            // the canonical anchor column even after comment preservation.
            if (lastTrivia.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                int preLastTriviaIndex = newLeadingTrivia.Count - 2;
                if (preLastTriviaIndex >= 0
                    && !newLeadingTrivia[preLastTriviaIndex].IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    newLeadingTrivia.Insert(newLeadingTrivia.Count - 1, newLine);
                    changesExist = true;
                }

                if (!string.Equals(lastTrivia.ToFullString(), expectedLastIndentation, StringComparison.Ordinal))
                {
                    lastTriviaIndex = newLeadingTrivia.Count - 1;
                    newLeadingTrivia[lastTriviaIndex] = SyntaxFactory.Whitespace(expectedLastIndentation);
                    changesExist = true;
                }
            }
            else
            {
                if (!lastTrivia.IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    newLeadingTrivia.Add(newLine);
                    changesExist = true;
                }

                if (expectedLastIndentation.Length > 0)
                {
                    newLeadingTrivia.Add(SyntaxFactory.Whitespace(expectedLastIndentation));
                    changesExist = true;
                }
            }

            return changesExist ? SyntaxFactory.TriviaList(newLeadingTrivia) : null;
        }

        private (bool ChangesExist, List<SyntaxTrivia> NewTrivia) ReformatTrivia(
            string expectedIndentation,
            string expectedLastIndentation,
            SyntaxTriviaList triviaList,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool changesExist = false;
            int lastTriviaIndex = triviaList.Count - 1;
            List<SyntaxTrivia> newTrivia = new(triviaList.Count + 2);

            for (int index = 0; index < triviaList.Count; index++)
            {
                SyntaxTrivia trivia = triviaList[index];

                if (trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                    && (index == 0 || triviaList[index - 1].IsKind(SyntaxKind.EndOfLineTrivia)))
                {
                    string indentation = index == lastTriviaIndex ? expectedLastIndentation : expectedIndentation;

                    if (!string.Equals(trivia.ToFullString(), indentation, StringComparison.Ordinal))
                    {
                        newTrivia.Add(SyntaxFactory.Whitespace(indentation));
                        changesExist = true;
                    }
                    else
                    {
                        newTrivia.Add(trivia);
                    }

                    continue;
                }

                if (expectedIndentation.Length > 0
                    && trivia.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia
                    && (index == 0 || !triviaList[index - 1].IsKind(SyntaxKind.WhitespaceTrivia)))
                {
                    // Inline comments need an explicit indentation step after rewriting so they remain
                    // visually attached to the anchored value instead of drifting left.
                    if (index > 0 && !triviaList[index - 1].IsKind(SyntaxKind.EndOfLineTrivia))
                    {
                        newTrivia.Add(newLine);
                    }

                    newTrivia.Add(SyntaxFactory.Whitespace(expectedIndentation));
                    changesExist = true;
                }

                SyntaxTree syntaxTree = node.SyntaxTree ?? throw new InvalidOperationException();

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

                newTrivia.Add(trivia);
            }

            return (changesExist, newTrivia);
        }
    }


    internal static bool HasSameContentAs(this SyntaxTrivia trivia, SyntaxTrivia other)
        => trivia.RawKind == other.RawKind
            && string.Equals(trivia.ToFullString(), other.ToFullString(), StringComparison.Ordinal);

    private static string? ReformatMultilineComment(
        this SyntaxTrivia trivia,
        string expectedIndentation,
        SyntaxTrivia newLine
    )
    {
        string[] lines = trivia.ToFullString().Split([newLine.ToString()], StringSplitOptions.None);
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
#pragma warning restore IDE0051

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SyntaxTriviaExtensions
{
    extension(SyntaxTriviaList triviaList)
    {
        /// <summary>
        /// Normalizes direct end-of-line trivia in a caller-owned list. Structured trivia,
        /// comment interiors, disabled text, and the number of line breaks are preserved.
        /// </summary>
        internal (SyntaxTriviaList TriviaList, bool Changed) NormalizeEndOfLineTrivia(SyntaxTrivia newLine)
        {
            if (!newLine.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                throw new ArgumentException("Expected end-of-line trivia.", nameof(newLine));
            }

            List<SyntaxTrivia>? result = null;
            string lineEnding = newLine.ToFullString();
            bool changed = false;

            for (int index = 0; index < triviaList.Count; index++)
            {
                SyntaxTrivia trivia = triviaList[index];
                if (trivia.IsKind(SyntaxKind.EndOfLineTrivia) && trivia.ToFullString() != lineEnding)
                {
                    result ??= triviaList.ToList();
                    result[index] = newLine;
                    changed = true;
                }
            }

            if (!changed)
            {
                return (triviaList, false);
            }

            return (result is null ? triviaList : SyntaxFactory.TriviaList(result), changed);
        }

        internal SyntaxTriviaList EnsureEndsWithEndOfLineTrivia(SyntaxTrivia newLine, out bool changed)
        {
            changed = false;

            while (triviaList.Count > 0 && triviaList[triviaList.Count - 1].IsKind(SyntaxKind.WhitespaceTrivia))
            {
                triviaList = triviaList.RemoveAt(triviaList.Count - 1);
                changed = true;
            }

            if (triviaList.Count > 0)
            {
                SyntaxTrivia lastTrivia = triviaList[triviaList.Count - 1];

                if (lastTrivia.IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    return triviaList;
                }
            }

            changed = true;
            return SyntaxFactory.TriviaList(triviaList.Append(newLine));
        }

        internal SyntaxTriviaList Trim()
        {
            int? startIndex = null;

            for (int i = 0; i < triviaList.Count; i++)
            {
                SyntaxTrivia trivia = triviaList[i];
                if (trivia.Kind() is SyntaxKind.EndOfLineTrivia or SyntaxKind.WhitespaceTrivia)
                {
                    continue;
                }

                startIndex = i;
                break;
            }

            // No non end of line trivia found
            if (startIndex == null)
            {
                return default(SyntaxTriviaList);
            }

            int endIndex = 0;

            for (int i = triviaList.Count - 1; i >= 0; i--)
            {
                SyntaxTrivia trivia = triviaList[i];
                if (trivia.Kind() is SyntaxKind.EndOfLineTrivia or SyntaxKind.WhitespaceTrivia)
                {
                    continue;
                }

                endIndex = i;
                break;
            }

            return SyntaxFactory.TriviaList(
                triviaList
                    .Skip(startIndex.Value)
                    .Take(endIndex - startIndex.Value + 1)
            );
        }

        internal SyntaxTriviaList ConcatTrivia(SyntaxTriviaList additionalTrivia, SyntaxTrivia newLine)
        {
            additionalTrivia = additionalTrivia.Trim();

            if (additionalTrivia.Count == 0)
            {
                return triviaList;
            }

            if (triviaList.Count == 0)
            {
                return SyntaxFactory.TriviaList(additionalTrivia.Append(newLine));
            }

            if (triviaList.Count == 1)
            {
                if (triviaList[0].IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    return SyntaxFactory.TriviaList(triviaList.Concat(additionalTrivia).Append(newLine));
                }

                if (triviaList[0].IsKind(SyntaxKind.WhitespaceTrivia))
                {
                    return SyntaxFactory.TriviaList(additionalTrivia.Append(newLine).Concat(triviaList));
                }

                return SyntaxFactory.TriviaList(
                    triviaList
                        .Append(newLine)
                        .Concat(additionalTrivia)
                        .Append(newLine)
                );
            }

            // All below if triviaList.Count > 1

            if (
                triviaList[triviaList.Count - 2].IsKind(SyntaxKind.EndOfLineTrivia)
                && triviaList[triviaList.Count - 1].IsKind(SyntaxKind.WhitespaceTrivia)
            )
            {
                List<SyntaxTrivia> newTriviaList = triviaList.ToList();
                newTriviaList.Insert(newTriviaList.Count - 2, newLine);
                newTriviaList.InsertRange(newTriviaList.Count - 2, additionalTrivia);

                return SyntaxFactory.TriviaList(newTriviaList);
            }

            if (triviaList[triviaList.Count - 1].IsKind(SyntaxKind.EndOfLineTrivia))
            {
                return SyntaxFactory.TriviaList(triviaList.Concat(additionalTrivia).Append(newLine));
            }

            if (triviaList[triviaList.Count - 1].IsKind(SyntaxKind.WhitespaceTrivia))
            {
                List<SyntaxTrivia> newTriviaList = triviaList.ToList();

                newTriviaList.Insert(newTriviaList.Count - 1, newLine);
                newTriviaList.InsertRange(newTriviaList.Count - 1, additionalTrivia.Append(newLine));

                return SyntaxFactory.TriviaList(newTriviaList);
            }

            return SyntaxFactory.TriviaList(
                triviaList
                    .Append(newLine)
                    .Concat(additionalTrivia)
                    .Append(newLine)
            );
        }
    }

    extension(SyntaxNode node)
    {
        internal (SyntaxTriviaList TrivialList, bool Changed) ReformatLeadingTrivia(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.AsSyntaxNodeOrToken().ReformatLeadingTrivia(options, indentCount, newLine, cancellationToken);

        internal (SyntaxTriviaList TrivialList, bool Changed) ReformatLeadingTrivia(
            FormattingOptions options,
            uint indentCount,
            uint lastIndentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    options,
                    indentCount,
                    lastIndentCount,
                    newLine,
                    cancellationToken
                );
    }

    extension(SyntaxToken token)
    {
        /// <summary>
        /// Normalizes the boundary before a following child, returning separate results for each owner.
        /// Comments, directives, and disabled text retain their contents and original side of the boundary.
        /// </summary>
        internal (
            SyntaxTriviaList TrailingTrivia,
            bool TrailingChanged,
            SyntaxTriviaList LeadingTrivia,
            bool LeadingChanged
        ) ReformatBoundaryTrivia(
            SyntaxNodeOrToken following,
            FormattingOptions options,
            uint indentCount,
            bool newLineRequired,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            bool newLineAfterMultilineComment = true
        )
        {
            SyntaxTree syntaxTree = token.SyntaxTree ?? throw new InvalidOperationException();

            SyntaxTriviaList trailingTrivia = token.TrailingTrivia;
            SyntaxTriviaList leadingTrivia = following.GetLeadingTrivia();

            // A plain list preserves the trivia's source positions. Combining them into a new
            // SyntaxTriviaList would reparent them, invalidating the spans used below.
            List<SyntaxTrivia> boundary = trailingTrivia.Concat(leadingTrivia).ToList();
            string indentation = options.GetIndentation(indentCount);
            List<SyntaxTrivia> trailingResult = [];
            List<SyntaxTrivia> leadingResult = [];
            List<(SyntaxTrivia Trivia, bool Leading)> horizontalWhitespace = [];
            bool leadingRegion = false;
            // A pending break and an already-emitted break are different: directives/disabled text
            // may include their own terminating EOL, which must not be duplicated.
            bool lineBreak = false;
            SyntaxTrivia? boundaryLineEnding = null;
            bool atLineStart = false;

            // Consume each whitespace/EOL run, then emit its required separator before the next
            // meaningful trivia. This removes structural gaps without inspecting comment interiors.
            // The scan and later comparisons touch only this boundary and its whitespace, never the
            // following child's subtree. Separate owners can recompute against the current boundary.
            for (int index = 0; index < boundary.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                SyntaxTrivia trivia = boundary[index];

                if (trivia.IsKind(SyntaxKind.WhitespaceTrivia))
                {
                    horizontalWhitespace.Add((trivia, index >= trailingTrivia.Count));
                    continue;
                }

                if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    // Preserve an existing break unless its ending is explicitly configured.
                    boundaryLineEnding ??= options.LineEnding is null ? trivia : newLine;
                    lineBreak = true;
                    continue;
                }

                bool leadingComment =
                    (lineBreak || atLineStart)
                    && trivia.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia;

                // Preserve ownership of meaningful trivia. Separators follow the side currently being
                // built; once leading trivia begins, subsequent separators belong to the child.
                List<SyntaxTrivia> separatorResult = leadingRegion ? leadingResult : trailingResult;
                List<SyntaxTrivia> triviaResult = index < trailingTrivia.Count ? trailingResult : leadingResult;

                if (lineBreak || leadingComment || trivia.IsDirective)
                {
                    if (!atLineStart)
                    {
                        separatorResult.Add(boundaryLineEnding ?? newLine);
                    }

                    if (!trivia.IsDirective && !trivia.IsKind(SyntaxKind.DisabledTextTrivia) && indentation.Length > 0)
                    {
                        triviaResult.Add(SyntaxFactory.Whitespace(indentation));
                    }
                }
                else
                {
                    // Inline whitespace keeps its exact bytes and ownership; only a broken boundary
                    // replaces it with structural indentation. This also preserves absent spaces.
                    foreach ((SyntaxTrivia whitespace, bool leading) in horizontalWhitespace)
                    {
                        (leading ? leadingResult : trailingResult).Add(whitespace);
                    }
                }

                horizontalWhitespace.Clear();
                triviaResult.Add(trivia);
                leadingRegion |= index >= trailingTrivia.Count;
                boundaryLineEnding = null;
                // Keep structured trivia and disabled text intact, including any embedded final EOL.
                // Their source-line position tells us whether the next separator already has a break.
                atLineStart =
                    trivia.IsDirective
                    || (trivia.IsKind(SyntaxKind.DisabledTextTrivia)
                        && syntaxTree.GetLineSpan(trivia.FullSpan, cancellationToken).EndLinePosition.Character == 0);

                lineBreak = atLineStart || trivia.IsKind(SyntaxKind.SingleLineCommentTrivia);
                // A standalone or multiline comment puts the following code below it. This is kept
                // separate from lineBreak so adjacent comments sharing a line remain together.
                // A terminator may stay inline after a trailing multiline comment's final line.
                // Standalone comments still require separation from the following token.
                newLineRequired |=
                    leadingComment
                    || ((newLineAfterMultilineComment || !trivia.IsKind(SyntaxKind.MultiLineCommentTrivia))
                        && trivia.FullSpan.IsMultiline(syntaxTree, cancellationToken));
            }

            // Complete the boundary immediately before the child's first token. Indentation goes
            // into its leading trivia; no delimiter, statement, or other child interior is rewritten.
            List<SyntaxTrivia> finalSeparatorResult = leadingRegion ? leadingResult : trailingResult;

            if (newLineRequired || lineBreak)
            {
                if (!atLineStart)
                {
                    finalSeparatorResult.Add(boundaryLineEnding ?? newLine);
                }

                if (indentation.Length > 0)
                {
                    leadingResult.Add(SyntaxFactory.Whitespace(indentation));
                }
            }
            else
            {
                foreach ((SyntaxTrivia whitespace, bool leading) in horizontalWhitespace)
                {
                    (leading ? leadingResult : trailingResult).Add(whitespace);
                }
            }

            SourceText sourceText = syntaxTree.GetText(cancellationToken);
            // Generated newLine has no source tree to read from. LF and CR share both kind and length,
            // so exact comparison needs its 1–2 characters. No node, boundary, or comment is serialized.
            string lineEnding = newLine.ToFullString();

            // Check the joined sequence first: Roslyn may assign the same whitespace to either side,
            // and that bookkeeping difference must not produce a diagnostic. Only an actual formatting
            // change needs the per-owner Changed results below. These are bounded comparison passes,
            // not repeated subtree scans or whole-boundary string allocations.
            if (
                !HasTriviaChanges(
                    boundary,
                    trailingResult.Concat(leadingResult).ToList(),
                    sourceText,
                    options.IndentStyle,
                    lineEnding,
                    cancellationToken
                )
            )
            {
                return (trailingTrivia, false, leadingTrivia, false);
            }

            return (
                SyntaxFactory.TriviaList(trailingResult),
                HasTriviaChanges(trailingTrivia, trailingResult, sourceText, options.IndentStyle, lineEnding, cancellationToken),
                SyntaxFactory.TriviaList(leadingResult),
                HasTriviaChanges(leadingTrivia, leadingResult, sourceText, options.IndentStyle, lineEnding, cancellationToken)
            );
        }

        internal (SyntaxTriviaList TrivialList, bool Changed) ReformatLeadingTrivia(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            token.AsSyntaxNodeOrToken().ReformatLeadingTrivia(options, indentCount, newLine, cancellationToken);

        internal (SyntaxTriviaList TrivialList, bool Changed) ReformatLeadingTrivia(
            FormattingOptions options,
            uint indentCount,
            uint lastIndentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            token.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    options,
                    indentCount,
                    lastIndentCount,
                    newLine,
                    cancellationToken
                );
    }

    private static bool HasTriviaChanges(
        IReadOnlyList<SyntaxTrivia> original,
        IReadOnlyList<SyntaxTrivia> normalized,
        SourceText sourceText,
        IndentStyle indentStyle,
        string lineEnding,
        CancellationToken cancellationToken
    )
    {
        if (original.Count != normalized.Count)
        {
            return true;
        }

        for (int index = 0; index < original.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SyntaxTrivia current = original[index];
            SyntaxTrivia expected = normalized[index];

            // Preserved comments/directives/disabled text still refer to their original trivia;
            // comparing that identity avoids scanning or allocating their contents.
            if (current == expected)
            {
                continue;
            }

            if (current.RawKind != expected.RawKind || current.FullSpan.Length != expected.FullSpan.Length)
            {
                return true;
            }

            if (current.Kind() is not (SyntaxKind.WhitespaceTrivia or SyntaxKind.EndOfLineTrivia))
            {
                return true;
            }

            // Replacement whitespace cannot be compared by identity. Equal kind/length can still
            // hide tabs versus spaces or LF versus CR, so inspect only these whitespace characters.
            // Retained whitespace uses its source span; generated whitespace is indentation, and
            // generated EOLs use the supplied lineEnding. Inline tabs are never indentation here.
            for (int character = 0; character < current.FullSpan.Length; character++)
            {
                char expectedCharacter =
                    expected.SyntaxTree is not null
                        ? sourceText[expected.FullSpan.Start + character]
                        : expected.IsKind(SyntaxKind.WhitespaceTrivia)
                            ? indentStyle == IndentStyle.Space ? ' ' : '\t'
                            : lineEnding[character];

                if (sourceText[current.FullSpan.Start + character] != expectedCharacter)
                {
                    return true;
                }
            }
        }

        return false;
    }

    extension(SyntaxNodeOrToken nodeOrToken)
    {
        internal (SyntaxTriviaList TrivialList, bool Changed) ReformatLeadingTrivia(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            nodeOrToken
                .ReformatLeadingTrivia(
                    expectedIndentation: options.GetIndentation(indentCount),
                    options.IndentStyle,
                    options.IndentSize,
                    newLine,
                    cancellationToken
                );

        internal (SyntaxTriviaList TrivialList, bool Changed) ReformatLeadingTrivia(
            FormattingOptions options,
            uint indentCount,
            uint lastIndentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            nodeOrToken
                .ReformatLeadingTrivia(
                    expectedIndentation: options.GetIndentation(indentCount),
                    expectedLastIndentation: options.GetIndentation(lastIndentCount),
                    options.IndentStyle,
                    options.IndentSize,
                    newLine,
                    cancellationToken
                );

        internal (SyntaxTriviaList TrivialList, bool Changed) ReformatLeadingTrivia(
            string expectedIndentation,
            IndentStyle indentStyle,
            uint indentSize,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
            => nodeOrToken.ReformatLeadingTrivia(
                expectedIndentation,
                expectedIndentation,
                indentStyle,
                indentSize,
                newLine,
                cancellationToken
            );

        internal (SyntaxTriviaList TrivialList, bool Changed) ReformatLeadingTrivia(
            string expectedIndentation,
            string expectedLastIndentation,
            IndentStyle indentStyle,
            uint indentSize,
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

                string triviaExpectedIndentation =
                    (index == triviaList.Count - 1)
                    && trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                        ? expectedLastIndentation
                        : expectedIndentation;

                if (trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                    // Guarantee that it is not whitespaces between comments `/* */ /* */` or `/* */ // Comment`
                    && (index == 0 || triviaList[index - 1].IsKind(SyntaxKind.EndOfLineTrivia))
                )
                {
                    if (trivia.Span.Length == triviaExpectedIndentation.Length)
                    {
                        newTrivia.Add(trivia);
                    }
                    else
                    {
                        // If no indentation expected, then whitespaces should be skipped
                        if (triviaExpectedIndentation.Length > 0)
                        {
                            newTrivia.Add(SyntaxFactory.Whitespace(triviaExpectedIndentation));
                        }
                        changesExist = true;
                    }

                    continue;
                }

                // The case when there were no indentation, but now they must be added
                if (triviaExpectedIndentation.Length > 0
                    && trivia.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia
                    // Guarantee that it is not second comment in `/* */ /* */` or `/* */ // Comment` case
                    && (index == 0 || triviaList[index - 1].IsKind(SyntaxKind.EndOfLineTrivia))
                )
                {
                    newTrivia.Add(SyntaxFactory.Whitespace(triviaExpectedIndentation));
                    changesExist = true;
                }

                if (trivia.IsKind(SyntaxKind.MultiLineCommentTrivia)
                    && trivia.FullSpan.IsMultiline(syntaxTree, cancellationToken))
                {
                    // When a multiline comment moves with the value, shift its internal indentation by
                    // a uniform delta so the comment body keeps the same relative shape.

                    // Determining if the comment has leading spaces, and it is not `/* */ /* */` case
                    string? leadingIndent =
                        index switch
                        {
                            0 => string.Empty,
                            1 when triviaList[0].IsKind(SyntaxKind.WhitespaceTrivia) => triviaList[0].ToFullString(),
                            >= 1 when triviaList[index - 1].IsKind(SyntaxKind.EndOfLineTrivia) => string.Empty,
                            >= 2 when triviaList[index - 2].IsKind(SyntaxKind.EndOfLineTrivia)
                                && triviaList[index - 1].IsKind(SyntaxKind.WhitespaceTrivia) => triviaList[index - 1].ToFullString(),
                            _ => null
                        };

                    string? result =
                        trivia.ReformatMultilineComment(
                            leadingIndent,
                            triviaExpectedIndentation,
                            indentStyle,
                            indentSize,
                            newLine
                        );
                    if (result is not null)
                    {
                        newTrivia.Add(SyntaxFactory.Comment(result));
                        changesExist = true;
                        continue;
                    }
                }

                // Potentially other types of trivia like: EndOfLineTrivia without changes, Directives and SingleLineCommentTrivia
                newTrivia.Add(trivia);
            }

            // Force the final trivia shape into newline + expected indentation so the value starts on
            // the canonical anchor column even after comment preservation.
            // But only if there is at least one trivia,
            // otherwise that's a no trivia case with syntax item position at 0 line index
            if (newTrivia.Count > 0)
            {
                int lastTriviaIndex = newTrivia.Count - 1;
                SyntaxTrivia lastTrivia = newTrivia[lastTriviaIndex];

                if (lastTrivia.IsKind(SyntaxKind.WhitespaceTrivia))
                {
                    int preLastTriviaIndex = newTrivia.Count - 2;
                    // Multiline comment followed by whitespaces, the nodeOrToken must be on a new line
                    if (preLastTriviaIndex >= 0
                        && !newTrivia[preLastTriviaIndex].IsEndOfLine())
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
                    if (!lastTrivia.IsEndOfLine())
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
        string? leadingIndent,
        string expectedIndentation,
        IndentStyle indentStyle,
        uint indentSize,
        SyntaxTrivia newLine
    )
    {
        string oneTabSpaces = new(' ', (int)indentSize);

        string[] lines =
            trivia.ToFullString()
                .Replace("\t", oneTabSpaces)
                .Replace("\r\n", "\n")
                .Replace("\r", "\n")
                .Split(['\n'], StringSplitOptions.None);

        leadingIndent =
            leadingIndent == null
                ? null
                : indentStyle == IndentStyle.Tab
                    ? leadingIndent.Replace("\t", oneTabSpaces)
                    : leadingIndent;

        expectedIndentation =
            indentStyle == IndentStyle.Tab
                ? expectedIndentation.Replace("\t", oneTabSpaces)
                : expectedIndentation;

        bool changesExist = false;

        int workingIndentationLength = leadingIndent?.Length ?? GetMinimumIndentation(lines, 1);
        int additionalIndentation = expectedIndentation.Length - workingIndentationLength;
        if (additionalIndentation == 0)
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

            int currentIndentationLength = CountIndentationLength(line);
            int expectedLineIndentationLength = currentIndentationLength + additionalIndentation;

            if (expectedLineIndentationLength == currentIndentationLength)
            {
                continue;
            }

            string expectedLineIndentation =
                expectedLineIndentationLength <= 0
                    ? string.Empty
                    : new string(' ', expectedLineIndentationLength);

            string newLineContent = expectedLineIndentation + line.Substring(currentIndentationLength);
            if (indentStyle == IndentStyle.Tab)
            {
                newLineContent = newLineContent.Replace(oneTabSpaces, "\t");
            }

            lines[index] = newLineContent;
            changesExist = true;
        }

        return changesExist ? string.Join(newLine.ToString(), lines) : null;
    }

    /// <summary>
    /// Before a following token, line documentation and directives include their terminating newline.
    /// </summary>
    private static bool IsEndOfLine(this SyntaxTrivia trivia) =>
        trivia.IsKind(SyntaxKind.EndOfLineTrivia)
        || trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
        || trivia.IsDirective;

    private static int CountIndentationLength(string line)
    {
        int count = 0;
        for (int i = 0; i < line.Length; i++)
        {
            if (line[i] is ' ')
            {
                count++;
            }
            else
            {
                break;
            }
        }
        return count;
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

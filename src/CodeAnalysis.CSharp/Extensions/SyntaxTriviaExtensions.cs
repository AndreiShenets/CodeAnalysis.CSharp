using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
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
        /// Comments keep their ownership; standalone comment indentation shifts as a unit.
        /// Directives and disabled text retain their contents and original side of the boundary.
        /// </summary>
        /// <remarks>
        /// Computes trailing and leading trivia for one boundary without replacing tokens or nodes.
        /// Callers apply each changed side according to ownership, including separately owned
        /// host/child boundaries.
        /// </remarks>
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
            int commentIndentationDelta = 0;

            // Consume each whitespace/EOL run, then emit its required separator before the next
            // meaningful trivia. Structural gaps are distinct from lines inside comment contents.
            // The scan and later comparisons touch only this boundary's trivia, never the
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
                    horizontalWhitespace.Clear();
                    // Preserve an existing break unless its ending is explicitly configured.
                    boundaryLineEnding ??= options.LineEnding is null ? trivia : newLine;
                    lineBreak = true;
                    commentIndentationDelta = 0;
                    continue;
                }

                bool leadingComment =
                    (lineBreak || atLineStart)
                    && trivia.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia;

                if (leadingComment)
                {
                    commentIndentationDelta =
                        GetCommentIndentationDelta(trivia, indentation, options.IndentSize, cancellationToken);

                }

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

                    if (trivia.IsDirective)
                    {
                        // A directive's prefix is separate trivia, but belongs to its protected line.
                        foreach ((SyntaxTrivia whitespace, bool leading) in horizontalWhitespace)
                        {
                            (leading ? leadingResult : trailingResult).Add(whitespace);
                        }
                    }
                    else if (!trivia.IsKind(SyntaxKind.DisabledTextTrivia) && indentation.Length > 0)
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
                // Adjacent comments on the same line move together, including a comment beginning
                // on the final line of a preceding multiline comment. Trailing code comments use zero delta.
                triviaResult.Add(
                    ReindentMultilineComment(
                        trivia,
                        commentIndentationDelta,
                        options.IndentStyle,
                        options.IndentSize,
                        cancellationToken
                    )
                );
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

            bool changesExist = false;
            int? commentIndentationDelta = null;

            List<SyntaxTrivia> newTrivia = new(triviaList.Count + 2);

            for (int index = 0; index < triviaList.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                SyntaxTrivia trivia = triviaList[index];

                // Roslyn stores directive indentation outside its structured trivia.
                // Keep that prefix with the directive rather than treating it as owned indentation.
                if (trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                    && index + 1 < triviaList.Count
                    && triviaList[index + 1].IsDirective)
                {
                    newTrivia.Add(trivia);
                    continue;
                }

                string triviaExpectedIndentation =
                    (index == triviaList.Count - 1)
                    && trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                        ? expectedLastIndentation
                        : expectedIndentation;

                if (trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                    // Guarantee that it is not whitespaces between comments `/* */ /* */` or `/* */ // Comment`
                    && (index == 0 || triviaList[index - 1].IsEndOfLine())
                )
                {
                    // Compare only the indentation trivia: equal lengths can hide a tabs/spaces mismatch.
                    if (trivia.ToFullString() == triviaExpectedIndentation)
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
                    && (index == 0 || triviaList[index - 1].IsEndOfLine())
                )
                {
                    newTrivia.Add(SyntaxFactory.Whitespace(triviaExpectedIndentation));
                    changesExist = true;
                }

                if (trivia.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia)
                {
                    commentIndentationDelta ??=
                        GetCommentIndentationDelta(trivia, expectedIndentation, indentSize, cancellationToken);

                    SyntaxTrivia formatted =
                        ReindentMultilineComment(trivia, commentIndentationDelta.Value, indentStyle, indentSize, cancellationToken);

                    changesExist |= formatted != trivia;
                    newTrivia.Add(formatted);
                }
                else
                {
                    // An explicit line ending or structured trivia ends the adjacent comment group.
                    if (!trivia.IsKind(SyntaxKind.WhitespaceTrivia))
                    {
                        commentIndentationDelta = null;
                    }

                    newTrivia.Add(trivia);
                }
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

                    if (lastTrivia.ToFullString() != expectedLastIndentation)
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

    private static int GetCommentIndentationDelta(
        SyntaxTrivia trivia,
        string expectedIndentation,
        uint indentSize,
        CancellationToken cancellationToken
    )
    {
        SourceText text = trivia.SyntaxTree!.GetText(cancellationToken);
        int lineStart = text.Lines.GetLineFromPosition(trivia.SpanStart).Start;
        int indentation = 0;

        for (int position = lineStart; position < trivia.SpanStart; position++)
        {
            char character = text[position];
            if (character is not (' ' or '\t'))
            {
                // A code token before the comment makes it trailing, not a standalone indentation owner.
                return 0;
            }

            indentation += character == '\t' ? (int)indentSize : 1;
        }

        int expectedWidth = 0;
        foreach (char character in expectedIndentation)
        {
            expectedWidth += character == '\t' ? (int)indentSize : 1;
        }

        return expectedWidth - indentation;
    }

    private static SyntaxTrivia ReindentMultilineComment(
        SyntaxTrivia trivia,
        int indentationDelta,
        IndentStyle indentStyle,
        uint indentSize,
        CancellationToken cancellationToken
    )
    {
        if (indentationDelta == 0
            || !trivia.IsKind(SyntaxKind.MultiLineCommentTrivia)
            || !trivia.FullSpan.IsMultiline(trivia.SyntaxTree!, cancellationToken))
        {
            return trivia;
        }

        // Only this comment's exact text is needed. Rebuild leading whitespace on continuation
        // lines while retaining their text, non-leading tabs, blank lines, and original EOL bytes.
        string comment = trivia.ToFullString();
        SourceText text = SourceText.From(comment);
        StringBuilder result = new(comment.Length);
        bool changed = false;

        foreach (TextLine line in text.Lines)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int contentStart = line.Start;
            int indentation = 0;

            while (contentStart < line.End && comment[contentStart] is ' ' or '\t')
            {
                indentation += comment[contentStart] == '\t' ? (int)indentSize : 1;
                contentStart++;
            }

            // The caller places the first line. Whitespace-only interior lines keep their exact bytes.
            int expectedWidth = Math.Max(0, indentation + indentationDelta);
            if (line.Start == 0 || contentStart == line.End || expectedWidth == indentation)
            {
                result.Append(comment, line.Start, line.SpanIncludingLineBreak.Length);
                continue;
            }

            if (indentStyle == IndentStyle.Tab)
            {
                result.Append('\t', expectedWidth / (int)indentSize);
                result.Append(' ', expectedWidth % (int)indentSize);
            }
            else
            {
                result.Append(' ', expectedWidth);
            }

            result.Append(comment, contentStart, line.EndIncludingLineBreak - contentStart);
            changed = true;
        }

        return changed ? SyntaxFactory.Comment(result.ToString()) : trivia;
    }

    /// <summary>
    /// Before a following token, line documentation and directives include their terminating newline.
    /// </summary>
    private static bool IsEndOfLine(this SyntaxTrivia trivia) =>
        trivia.IsKind(SyntaxKind.EndOfLineTrivia)
        || trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
        || trivia.IsDirective;
}

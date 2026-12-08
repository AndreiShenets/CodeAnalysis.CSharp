using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

/// <summary>
/// Protected-trivia operations on one gap of the <see cref="GapTable"/>: boundary layout, blank-line separation,
/// whitespace-only joins and leading-trivia reindentation. Comments keep their side of the gap, directives and
/// disabled text keep their bytes, and comment interiors move as one block.
/// </summary>
/// <remarks>
/// Every check reads trivia text rather than source spans, so a gap rewritten earlier in the pass is measured as it
/// now stands. Results are returned for the caller to write; nothing here edits the table.
/// </remarks>
internal static class GapTrivia
{
    /// <summary>
    /// Normalizes one gap for a selected boundary layout. Comments keep their ownership; standalone comment
    /// indentation shifts as a unit. Directives and disabled text retain their contents and side of the gap.
    /// </summary>
    /// <example>With <c>BetweenStatements(2)</c> from <c>;</c> to <c>return</c>:
    /// <code>
    /// // Before:
    ///         M(); /* keep */ return;
    /// // After:
    ///         M(); /* keep */
    ///         return;
    /// </code></example>
    internal static (SyntaxTriviaList Trailing, SyntaxTriviaList Leading) ReformatBoundary(
        GapTable gaps,
        int gapIndex,
        BoundaryLayout layout,
        FormattingOptions options,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    )
    {
        bool fileStart = gapIndex == 0;
        SyntaxTriviaList trailingTrivia = gaps.GetGapTrailing(gapIndex);
        SyntaxTriviaList leadingTrivia = gaps.GetLeading(gapIndex);

        // A gap beside a frozen node or token stays as written, at the start of the file too.
        // When a pragma restore ends the disabled region inside the following token's leading trivia,
        // keep everything through that restore verbatim and format only the restored leading trivia after it.
        if (gaps.IsFrozenGap(gapIndex))
        {
            return ReformatFrozenBoundary(
                gaps,
                gapIndex,
                layout,
                options,
                newLine,
                cancellationToken
            );
        }

        if (!fileStart
            && !gaps.GapHasBreak(gapIndex)
            && !layout.BreakRequired
            && IsWhitespaceOnly(trailingTrivia, leadingTrivia)
        )
        {
            return (trailingTrivia, leadingTrivia);
        }

        if (!fileStart
            && gaps.GapHasBreak(gapIndex)
            && !gaps[gapIndex].IsKind(SyntaxKind.EndOfFileToken)
            && IsCanonicalBrokenWhitespace(trailingTrivia, leadingTrivia, newLine, options, layout.CodeIndent)
        )
        {
            return (trailingTrivia, leadingTrivia);
        }

        int boundaryCount = trailingTrivia.Count + leadingTrivia.Count;
        int firstDirective = -1;
        int lastDirective = -1;

        for (int index = 0; index < boundaryCount; index++)
        {
            if (GetBoundaryTrivia(trailingTrivia, leadingTrivia, index).IsDirective)
            {
                firstDirective = firstDirective < 0 ? index : firstDirective;
                lastDirective = index;
            }
        }

        string indentation = options.GetIndentation(layout.CodeIndent);
        string commentIndentation = options.GetIndentation(layout.CommentIndent);
        bool newLineRequired = layout.BreakRequired;
        List<SyntaxTrivia> trailingResult = [];
        List<SyntaxTrivia> leadingResult = [];
        List<(SyntaxTrivia Trivia, bool Leading)> horizontalWhitespace = [];
        List<(SyntaxTrivia Trivia, bool Leading)> whitespaceRun = [];
        bool leadingRegion = fileStart;

        // A pending break and an already-emitted break are different: directives/disabled text
        // may include their own terminating EOL, which must not be duplicated.
        bool lineBreak = false;
        SyntaxTrivia? boundaryLineEnding = null;
        bool atLineStart = fileStart;
        int commentIndentationDelta = 0;

        for (int index = 0; index < boundaryCount; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            SyntaxTrivia trivia = GetBoundaryTrivia(trailingTrivia, leadingTrivia, index);

            if (trivia.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                horizontalWhitespace.Add((trivia, index >= trailingTrivia.Count));
                whitespaceRun.Add((trivia, index >= trailingTrivia.Count));
                continue;
            }

            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                whitespaceRun.Add((trivia, index >= trailingTrivia.Count));
                horizontalWhitespace.Clear();

                // Preserve an existing break unless its ending is explicitly configured.
                boundaryLineEnding ??=
                    options.LineEnding == EndOfLine.Infer
                        ? trivia
                        : newLine;

                lineBreak = true;
                commentIndentationDelta = 0;
                continue;
            }

            bool leadingComment =
                (lineBreak || atLineStart)
                && IsComment(trivia);

            if (leadingComment)
            {
                commentIndentationDelta =
                    GetCommentIndentationDelta(
                        trailingTrivia,
                        leadingTrivia,
                        index,
                        fileStart,
                        commentIndentation,
                        options.IndentSize
                    );
            }

            // Preserve ownership of meaningful trivia. Separators follow the side currently being
            // built; once leading trivia begins, subsequent separators belong to the child.
            List<SyntaxTrivia> separatorResult = leadingRegion ? leadingResult : trailingResult;

            List<SyntaxTrivia> triviaResult =
                index < trailingTrivia.Count
                    ? trailingResult
                    : leadingResult;

            if (lineBreak || leadingComment || trivia.IsDirective)
            {
                if (!EmitPreservedBreaks(index) && !atLineStart)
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
                else if (
                    !trivia.IsKind(SyntaxKind.DisabledTextTrivia)
                    && commentIndentation.Length > 0
                )
                {
                    triviaResult.Add(SyntaxFactory.Whitespace(commentIndentation));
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
            whitespaceRun.Clear();

            // Adjacent comments on the same line move together, including a comment beginning
            // on the final line of a preceding multiline comment. Trailing code comments use zero delta.
            // A documentation comment moves as one block: its continuation lines take the new indentation.
            triviaResult.Add(
                trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
                    ? ReindentDocumentationLines(trivia, commentIndentation, cancellationToken)
                    : ReindentMultilineComment(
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
            // Their text tells us whether the next separator already has a break.
            atLineStart =
                trivia.IsDirective
                || (
                    trivia.Kind()
                        is SyntaxKind.DisabledTextTrivia
                        or SyntaxKind.SingleLineDocumentationCommentTrivia
                        or SyntaxKind.MultiLineDocumentationCommentTrivia
                    && EndsWithLineBreak(trivia)
                );

            lineBreak =
                atLineStart
                || trivia.IsKind(SyntaxKind.SingleLineCommentTrivia);

            // A standalone or multiline comment puts the following code below it. This is kept
            // separate from lineBreak so adjacent comments sharing a line remain together.
            // Only an owner selecting Attached permits code on a trailing multiline comment's final line.
            newLineRequired |=
                leadingComment
                || (
                    (
                        layout.BreakAfterMultilineComment
                        || !trivia.IsKind(SyntaxKind.MultiLineCommentTrivia)
                    )
                    && GapTable.ContainsLineBreak(trivia)
                );
        }

        List<SyntaxTrivia> finalSeparatorResult = leadingRegion ? leadingResult : trailingResult;

        if (!layout.HasFollowingCode)
        {
            // EOF owns no code prefix: retain the final whitespace run without adding a separator.
            // Its breaks still take a configured line ending, and so does a bare CR right before the first
            // of them, which would otherwise read back as one CRLF with it.
            if (options.LineEnding != EndOfLine.Infer
                && whitespaceRun.Count > 0
                && whitespaceRun[0].Trivia.IsKind(SyntaxKind.EndOfLineTrivia)
            )
            {
                ReplaceFinalBareCarriageReturn(
                    whitespaceRun[0].Leading
                        ? leadingResult
                        : trailingResult
                );
            }

            foreach ((SyntaxTrivia trivia, bool leading) in whitespaceRun)
            {
                (leading ? leadingResult : trailingResult).Add(
                    trivia.IsKind(SyntaxKind.EndOfLineTrivia)
                    && options.LineEnding != EndOfLine.Infer
                        ? newLine
                        : trivia
                );
            }
        }
        else if (newLineRequired || lineBreak)
        {
            if (!EmitPreservedBreaks(boundaryCount)
                && !atLineStart
            )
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

        // Roslyn may assign the same whitespace to either side; that bookkeeping difference is no change.
        if (SameJoinedText(trailingTrivia, leadingTrivia, trailingResult, leadingResult))
        {
            return (trailingTrivia, leadingTrivia);
        }

        return (SyntaxFactory.TriviaList(trailingResult), SyntaxFactory.TriviaList(leadingResult));

        // Gives the last emitted trivia the configured ending when it ends with a bare CR, so a following
        // configured LF does not read back as one CRLF with it.
        void ReplaceFinalBareCarriageReturn(List<SyntaxTrivia> result)
        {
            if (result.Count > 0
                && newLine.IsEquivalentTo(SyntaxFactory.LineFeed)
                && EndsWithBareCarriageReturn(result[result.Count - 1])
            )
            {
                result[result.Count - 1] = WithFinalBreak(result[result.Count - 1], newLine);
            }
        }

        // Appends the captured whitespace run through its last EOL when grouping must be preserved.
        bool EmitPreservedBreaks(int position)
        {
            if (!layout.PreservesBlankLines(position, firstDirective, lastDirective))
            {
                return false;
            }

            int firstBreak = whitespaceRun.FindIndex(static item => item.Trivia.IsKind(SyntaxKind.EndOfLineTrivia));
            int lastBreak = whitespaceRun.FindLastIndex(static item => item.Trivia.IsKind(SyntaxKind.EndOfLineTrivia));

            // CR followed immediately by LF is parsed as ONE line ending, so normalizing the next empty line
            // to LF would erase it: "#nullable enable\r\r" -> "#nullable enable\r\n". The directive's
            // own CR takes the configured ending too.
            if (atLineStart
                && firstBreak == 0
                && options.LineEnding != EndOfLine.Infer
            )
            {
                ReplaceFinalBareCarriageReturn(
                    whitespaceRun[0].Leading
                        ? leadingResult
                        : trailingResult
                );
            }

            // Preserve blank-line contents and ordering, but the final prefix is owned indentation.
            // A directive has already terminated its line, so whitespace before the first EOL
            // in that partition belongs to a blank line rather than trailing code whitespace.
            for (int index = atLineStart ? 0 : firstBreak; firstBreak >= 0 && index <= lastBreak; index++)
            {
                (SyntaxTrivia trivia, bool leading) = whitespaceRun[index];

                (leading ? leadingResult : trailingResult).Add(
                    trivia.IsKind(SyntaxKind.EndOfLineTrivia)
                    && options.LineEnding != EndOfLine.Infer
                        ? newLine
                        : trivia
                );
            }

            return firstBreak >= 0;
        }
    }

    /// <summary>
    /// Ensures a blank line at an already broken entry boundary. Leading comment groups stay with the following
    /// entry; directives partition the gap into independently separated groups. Only inserts EOL trivia.
    /// </summary>
    /// <example>Applied to the A/B boundary:
    /// <code>
    /// // Before:
    /// class A { }
    /// // B's comment.
    /// class B { }
    /// // After:
    /// class A { }
    ///
    /// // B's comment.
    /// class B { }
    /// </code></example>
    internal static (SyntaxTriviaList Trailing, SyntaxTriviaList Leading) EnsureBlankLines(
        GapTable gaps,
        int gapIndex,
        SyntaxTriviaList trailing,
        SyntaxTriviaList leading,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    )
    {
        if (gaps.IsFrozenGap(gapIndex))
        {
            return (trailing, leading);
        }

        int originalTrailingCount = trailing.Count;
        int boundaryCount = trailing.Count + leading.Count;
        List<int> insertions = [];
        bool gapRequired = true;
        bool afterProtectedTrivia = false;
        int runStart = 0;
        int firstBreak = -1;
        int breaks = 0;

        for (int index = 0; index <= boundaryCount; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            SyntaxTrivia trivia =
                index < boundaryCount
                    ? GetBoundaryTrivia(trailing, leading, index)
                    : default;

            if (trivia.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                continue;
            }

            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                firstBreak = firstBreak < 0 ? index : firstBreak;
                breaks++;
                continue;
            }

            bool protectedContinuation =
                trivia.IsKind(SyntaxKind.DisabledTextTrivia)
                || (afterProtectedTrivia && trivia.IsDirective);

            if (gapRequired
                && breaks > 0
                && !protectedContinuation
            )
            {
                if (breaks < 2)
                {
                    insertions.Add(firstBreak >= 0 ? firstBreak + 1 : runStart);
                }

                gapRequired = false;
            }

            // A directive already contains its terminating EOL. Disabled text is opaque;
            // wait for the next directive before resuming active-boundary separation.
            if (trivia.IsDirective)
            {
                gapRequired = true;
            }
            else if (trivia.IsKind(SyntaxKind.DisabledTextTrivia))
            {
                gapRequired = false;
            }

            afterProtectedTrivia =
                trivia.IsDirective
                || trivia.IsKind(SyntaxKind.DisabledTextTrivia);

            breaks = trivia.IsDirective ? 1 : 0;
            firstBreak = -1;
            runStart = index + 1;
        }

        // Apply right to left so all insertion positions refer to the original boundary snapshot.
        for (int index = insertions.Count - 1; index >= 0; index--)
        {
            int position = insertions[index];

            // An inserted break next to a bare CR or LF would read back as one CRLF and lose the gap, so the
            // adjacent break takes the supplied ending too, including a directive's own final break.
            if (position > 0
                && JoinsIntoOneBreak(
                    GetBoundaryTrivia(trailing, leading, position - 1),
                    newLine
                )
            )
            {
                (trailing, leading) =
                    ReplaceBoundaryTrivia(
                        trailing,
                        leading,
                        position - 1,
                        WithFinalBreak(
                            GetBoundaryTrivia(trailing, leading, position - 1),
                            newLine
                        )
                    );
            }

            if (position < trailing.Count + leading.Count
                && JoinsIntoOneBreak(
                    newLine,
                    GetBoundaryTrivia(trailing, leading, position)
                )
            )
            {
                (trailing, leading) = ReplaceBoundaryTrivia(trailing, leading, position, newLine);
            }

            if (position <= originalTrailingCount)
            {
                trailing = trailing.Insert(position, newLine);
            }
            else
            {
                leading = leading.Insert(position - originalTrailingCount, newLine);
            }
        }

        return (trailing, leading);
    }

    /// <summary>
    /// Joins a separated whitespace-only gap with a selected separator. Inline and protected gaps stay exact.
    /// Returns null when the gap is not joined.
    /// </summary>
    /// <example>With one space: <c>=&gt;</c> / blank / <c>0;</c> becomes <c>=&gt; 0;</c>;
    /// <c>=&gt; // explanation</c> / <c>0;</c> stays.</example>
    internal static (SyntaxTriviaList Trailing, SyntaxTriviaList Leading)? JoinWhitespaceOnly(
        GapTable gaps,
        int gapIndex,
        SyntaxTriviaList separator
    )
    {
        if (!gaps.GapHasBreak(gapIndex)
            || gaps.IsFrozenGap(gapIndex)
            || !IsWhitespaceOnlyGap(gaps, gapIndex)
        )
        {
            return null;
        }

        return (separator, default);
    }

    /// <summary>Tests whether every trivia of a gap is whitespace or an end of line.</summary>
    internal static bool IsWhitespaceOnlyGap(GapTable gaps, int gapIndex)
    {
        foreach (SyntaxTrivia trivia in gaps.GetGapTrailing(gapIndex))
        {
            if (
                trivia.Kind() is not (
                    SyntaxKind.WhitespaceTrivia
                    or SyntaxKind.EndOfLineTrivia
                )
            )
            {
                return false;
            }
        }

        foreach (SyntaxTrivia trivia in gaps.GetLeading(gapIndex))
        {
            if (
                trivia.Kind() is not (
                    SyntaxKind.WhitespaceTrivia
                    or SyntaxKind.EndOfLineTrivia
                )
            )
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Reindents a token's standalone leading comments at <paramref name="expectedIndentation"/> and the token at
    /// <paramref name="expectedLastIndentation"/>. An inline token with whitespace-only leading trivia stays.
    /// </summary>
    /// <example>For <c>}</c> with comment level 2 and token level 1:
    /// <code>
    /// // Before:
    ///     {
    /// // Finished.
    /// }
    /// // After:
    ///     {
    ///         // Finished.
    ///     }
    /// </code></example>
    internal static SyntaxTriviaList ReformatLeadingTrivia(
        GapTable gaps,
        int tokenIndex,
        string expectedIndentation,
        string expectedLastIndentation,
        IndentStyle indentStyle,
        uint indentSize,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    )
    {
        SyntaxTriviaList triviaList = gaps.GetLeading(tokenIndex);

        if (gaps.IsFrozenToken(tokenIndex))
        {
            return triviaList;
        }

        // An absent inline prefix is not missing indentation.
        if (!IsLeading(gaps, tokenIndex)
            && triviaList.All(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia))
        )
        {
            return triviaList;
        }

        if (triviaList.Count == 0)
        {
            return expectedLastIndentation.Length == 0
                ? default
                : SyntaxFactory.TriviaList(SyntaxFactory.Whitespace(expectedLastIndentation));
        }

        SyntaxTriviaList previousTrailing = gaps.GetGapTrailing(tokenIndex);
        bool changesExist = false;
        int? commentIndentationDelta = null;
        int frozenPrefixEnd = triviaList.GetLastPragmaRestoreIndex();

        List<SyntaxTrivia> newTrivia = new(triviaList.Count + 2);

        for (int index = 0; index < triviaList.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            SyntaxTrivia trivia = triviaList[index];

            if (index <= frozenPrefixEnd)
            {
                newTrivia.Add(trivia);
                continue;
            }

            // Roslyn stores directive indentation outside its structured trivia.
            if (trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                && index + 1 < triviaList.Count
                && triviaList[index + 1].IsDirective
            )
            {
                newTrivia.Add(trivia);
                continue;
            }

            // A whitespace-only line keeps no whitespace: it is a blank line, not indentation.
            if (trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                && (
                    index == 0
                    || IsEndOfLine(triviaList[index - 1])
                )
                && index + 1 < triviaList.Count
                && triviaList[index + 1].IsKind(SyntaxKind.EndOfLineTrivia)
            )
            {
                changesExist = true;
                continue;
            }

            string triviaExpectedIndentation =
                index == triviaList.Count - 1
                && trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                    ? expectedLastIndentation
                    : expectedIndentation;

            if (trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                && (
                    index == 0
                    || IsEndOfLine(triviaList[index - 1])
                )
            )
            {
                if (trivia.ToFullString() == triviaExpectedIndentation)
                {
                    newTrivia.Add(trivia);
                }
                else
                {
                    if (triviaExpectedIndentation.Length > 0)
                    {
                        newTrivia.Add(SyntaxFactory.Whitespace(triviaExpectedIndentation));
                    }

                    changesExist = true;
                }

                continue;
            }

            if (triviaExpectedIndentation.Length > 0
                && IsComment(trivia)
                && (
                    index == 0
                    || IsEndOfLine(triviaList[index - 1])
                )
            )
            {
                newTrivia.Add(SyntaxFactory.Whitespace(triviaExpectedIndentation));
                changesExist = true;
            }

            if (trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia))
            {
                commentIndentationDelta = null;

                SyntaxTrivia formatted = ReindentDocumentationLines(trivia, expectedIndentation, cancellationToken);

                changesExist |= formatted != trivia;
                newTrivia.Add(formatted);

                continue;
            }

            if (trivia.Kind()
                is SyntaxKind.SingleLineCommentTrivia
                or SyntaxKind.MultiLineCommentTrivia
                or SyntaxKind.MultiLineDocumentationCommentTrivia
            )
            {
                commentIndentationDelta ??=
                    GetCommentIndentationDelta(
                        previousTrailing,
                        triviaList,
                        previousTrailing.Count + index,
                        tokenIndex == 0,
                        expectedIndentation,
                        indentSize
                    );

                SyntaxTrivia formatted =
                    ReindentMultilineComment(
                        trivia,
                        commentIndentationDelta.Value,
                        indentStyle,
                        indentSize,
                        cancellationToken
                    );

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

        // Force the final trivia shape into newline + expected indentation.
        if (newTrivia.Count > 0)
        {
            int lastTriviaIndex = newTrivia.Count - 1;
            SyntaxTrivia lastTrivia = newTrivia[lastTriviaIndex];

            if (lastTrivia.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                int preLastTriviaIndex = newTrivia.Count - 2;

                // Multiline comment followed by whitespaces, the token must be on a new line.
                if (preLastTriviaIndex >= 0
                    && !IsEndOfLine(newTrivia[preLastTriviaIndex])
                )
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
                if (!IsEndOfLine(lastTrivia))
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

        return changesExist
            ? SyntaxFactory.TriviaList(newTrivia)
            : triviaList;
    }

    /// <summary>
    /// Tests whether a token begins its line: its gap breaks and only whitespace follows the last break, or it is
    /// the first token of the file with whitespace-only leading trivia.
    /// </summary>
    /// <example><c>using System;</c> has a leading <c>using</c> but an inline <c>;</c>.</example>
    internal static bool IsLeading(GapTable gaps, int tokenIndex)
    {
        SyntaxTriviaList leading = gaps.GetLeading(tokenIndex);

        for (int index = leading.Count - 1; index >= 0; index--)
        {
            SyntaxTrivia trivia = leading[index];

            if (trivia.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                continue;
            }

            return EndsLine(trivia);
        }

        if (tokenIndex == 0)
        {
            return true;
        }

        SyntaxTriviaList trailing = gaps.GetGapTrailing(tokenIndex);

        for (int index = trailing.Count - 1; index >= 0; index--)
        {
            SyntaxTrivia trivia = trailing[index];

            if (trivia.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                continue;
            }

            return EndsLine(trivia);
        }

        // The previous token ends here; a multiline token such as a raw string still ends inside its own line.
        return false;
    }

    private static bool IsComment(SyntaxTrivia trivia) =>
        trivia.Kind()
            is SyntaxKind.SingleLineCommentTrivia
            or SyntaxKind.MultiLineCommentTrivia
            or SyntaxKind.SingleLineDocumentationCommentTrivia
            or SyntaxKind.MultiLineDocumentationCommentTrivia;

    /// <summary>Normalizes direct end-of-line trivia in a list; structured trivia and comment interiors stay.</summary>
    private static SyntaxTriviaList NormalizeEndOfLineTrivia(SyntaxTriviaList triviaList, SyntaxTrivia newLine)
    {
        List<SyntaxTrivia>? result = null;
        string lineEnding = newLine.ToFullString();

        for (int index = 0; index < triviaList.Count; index++)
        {
            SyntaxTrivia trivia = triviaList[index];

            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia)
                && trivia.ToFullString() != lineEnding
            )
            {
                result ??= [.. triviaList];
                result[index] = newLine;
            }
        }

        return result is null
            ? triviaList
            : SyntaxFactory.TriviaList(result);
    }

    private static (SyntaxTriviaList Trailing, SyntaxTriviaList Leading) ReformatFrozenBoundary(
        GapTable gaps,
        int gapIndex,
        BoundaryLayout layout,
        FormattingOptions options,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    )
    {
        SyntaxTriviaList trailingTrivia = gaps.GetGapTrailing(gapIndex);
        SyntaxTriviaList leadingTrivia = gaps.GetLeading(gapIndex);

        // A configured line ending still applies to the active trivia on either side of the frozen region.
        bool configuredEnding = options.LineEnding != EndOfLine.Infer;

        int trailingOwner = gaps.GetGapTrailingOwner(gapIndex);

        SyntaxTriviaList activeTrailing =
            configuredEnding
            && trailingOwner >= 0
            && !gaps.IsFrozenToken(trailingOwner)
                ? NormalizeEndOfLineTrivia(trailingTrivia, newLine)
                : trailingTrivia;

        int restoreIndex = leadingTrivia.GetLastPragmaRestoreIndex();

        if (!gaps.IsFrozenToken(gapIndex) && restoreIndex >= 0)
        {
            SyntaxTriviaList restoredLeading =
                ReformatLeadingTrivia(
                    gaps,
                    gapIndex,
                    options.GetIndentation(layout.CommentIndent),
                    options.GetIndentation(layout.CodeIndent),
                    options.IndentStyle,
                    options.IndentSize,
                    newLine,
                    cancellationToken
                );

            if (configuredEnding)
            {
                // Everything through the restore is kept verbatim, so the prefix keeps its trivia count.
                SyntaxTriviaList restoredTail =
                    NormalizeEndOfLineTrivia(
                        SyntaxFactory.TriviaList(restoredLeading.Skip(restoreIndex + 1)),
                        newLine
                    );

                restoredLeading =
                    SyntaxFactory.TriviaList(
                        restoredLeading.Take(restoreIndex + 1)
                            .Concat(restoredTail)
                    );
            }

            // The file end keeps the presence of a final newline, so no break is added before it.
            if (!layout.HasFollowingCode
                && leadingTrivia.Count > 0
                && !leadingTrivia.Last()
                    .IsKind(SyntaxKind.EndOfLineTrivia)
                && !leadingTrivia.Last()
                    .IsKind(SyntaxKind.WhitespaceTrivia)
            )
            {
                int end = restoredLeading.Count;

                while (
                    end > restoreIndex + 1
                    && restoredLeading[end - 1].Kind()
                        is SyntaxKind.EndOfLineTrivia
                        or SyntaxKind.WhitespaceTrivia
                )
                {
                    end--;
                }

                restoredLeading = SyntaxFactory.TriviaList(restoredLeading.Take(end));
            }

            // A bare CR from the restore on, its own included, must not read back as one CRLF with the
            // formatted break after it.
            restoredLeading = SeparateJoiningBreaks(restoredLeading, restoreIndex, newLine);

            return (activeTrailing, restoredLeading);
        }

        // Active trivia before a disabling pragma takes the configured ending too, so it cannot read back
        // as one CRLF with the active trailing break before it.
        int disableIndex = leadingTrivia.GetFirstPragmaDisableIndex();

        if (configuredEnding && disableIndex > 0)
        {
            SyntaxTriviaList activePrefix =
                NormalizeEndOfLineTrivia(
                    SyntaxFactory.TriviaList(leadingTrivia.Take(disableIndex)),
                    newLine
                );

            return (
                activeTrailing,
                SyntaxFactory.TriviaList(activePrefix.Concat(leadingTrivia.Skip(disableIndex)))
            );
        }

        return (activeTrailing, leadingTrivia);
    }

    /// <summary>
    /// Returns the width change a standalone comment's continuation lines take: the expected indentation width minus
    /// the comment's current column. A comment after code on its line is trailing and returns 0.
    /// </summary>
    private static int GetCommentIndentationDelta(
        SyntaxTriviaList trailing,
        SyntaxTriviaList leading,
        int index,
        bool fileStart,
        string expectedIndentation,
        uint indentSize
    )
    {
        int column = 0;
        bool standalone = fileStart;

        for (int position = index - 1; position >= 0; position--)
        {
            SyntaxTrivia trivia = GetBoundaryTrivia(trailing, leading, position);

            if (trivia.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                foreach (char character in trivia.ToFullString())
                {
                    column +=
                        character switch
                        {
                            '\t' => (int)indentSize,
                            ' ' => 1,
                            _ => 0
                        };

                    if (character is not (' ' or '\t'))
                    {
                        return 0;
                    }
                }

                continue;
            }

            standalone = EndsLine(trivia);
            break;
        }

        if (!standalone)
        {
            return 0;
        }

        int expectedWidth = 0;

        foreach (char character in expectedIndentation)
        {
            expectedWidth += character == '\t' ? (int)indentSize : 1;
        }

        return expectedWidth - column;
    }

    private static bool EndsLine(SyntaxTrivia trivia) =>
        trivia.IsKind(SyntaxKind.EndOfLineTrivia)
        || (
            (
                trivia.IsDirective
                || trivia.Kind()
                    is SyntaxKind.SingleLineDocumentationCommentTrivia
                    or SyntaxKind.DisabledTextTrivia
                    or SyntaxKind.MultiLineDocumentationCommentTrivia
                    or SyntaxKind.SkippedTokensTrivia
            )
            && EndsWithLineBreak(trivia)
        );

    private static bool EndsWithLineBreak(SyntaxTrivia trivia)
    {
        string text = trivia.ToFullString();

        return text.Length > 0
            && GapTable.IsLineBreak(text[text.Length - 1]);
    }

    private static bool SameJoinedText(
        SyntaxTriviaList originalTrailing,
        SyntaxTriviaList originalLeading,
        List<SyntaxTrivia> trailing,
        List<SyntaxTrivia> leading
    )
    {
        int count = originalTrailing.Count + originalLeading.Count;

        if (count == trailing.Count + leading.Count)
        {
            bool identical = true;

            for (int index = 0; index < count; index++)
            {
                SyntaxTrivia expected =
                    index < trailing.Count
                        ? trailing[index]
                        : leading[index - trailing.Count];

                if (GetBoundaryTrivia(originalTrailing, originalLeading, index) != expected)
                {
                    identical = false;
                    break;
                }
            }

            if (identical)
            {
                return true;
            }
        }

        StringBuilder original = new();
        StringBuilder result = new();

        _ = original.Append(originalTrailing.ToFullString())
            .Append(originalLeading.ToFullString());

        foreach (SyntaxTrivia trivia in trailing)
        {
            _ = result.Append(trivia.ToFullString());
        }

        foreach (SyntaxTrivia trivia in leading)
        {
            _ = result.Append(trivia.ToFullString());
        }

        return original.ToString() == result.ToString();
    }

    private static SyntaxTrivia GetBoundaryTrivia(SyntaxTriviaList trailing, SyntaxTriviaList leading, int index) =>
        index < trailing.Count
            ? trailing[index]
            : leading[index - trailing.Count];

    private static (SyntaxTriviaList Trailing, SyntaxTriviaList Leading) ReplaceBoundaryTrivia(
        SyntaxTriviaList trailing,
        SyntaxTriviaList leading,
        int index,
        SyntaxTrivia replacement
    ) =>
        index < trailing.Count
            ? (
                trailing.RemoveAt(index)
                    .Insert(index, replacement),
                leading
            )
            : (
                trailing,
                leading.RemoveAt(index - trailing.Count)
                    .Insert(index - trailing.Count, replacement)
            );

    /// <summary>Two adjacent breaks read back as one CRLF: a bare CR (or a trivia ending with one) then a bare LF.</summary>
    private static bool JoinsIntoOneBreak(SyntaxTrivia first, SyntaxTrivia second) =>
        EndsWithBareCarriageReturn(first)
        && second.IsEquivalentTo(SyntaxFactory.LineFeed);

    private static SyntaxTriviaList SeparateJoiningBreaks(SyntaxTriviaList triviaList, int start, SyntaxTrivia newLine)
    {
        List<SyntaxTrivia> result = [.. triviaList];
        bool changed = false;
        bool carriageReturnEnding = newLine.IsEquivalentTo(SyntaxFactory.CarriageReturn);

        for (int index = Math.Max(0, start); index + 1 < result.Count; index++)
        {
            if (!JoinsIntoOneBreak(result[index], result[index + 1]))
            {
                continue;
            }

            if (carriageReturnEnding)
            {
                result[index + 1] = newLine;
            }
            else
            {
                result[index] = WithFinalBreak(result[index], newLine);
            }

            changed = true;
        }

        return changed
            ? SyntaxFactory.TriviaList(result)
            : triviaList;
    }

    private static bool EndsWithBareCarriageReturn(SyntaxTrivia trivia) =>
        trivia.IsEquivalentTo(SyntaxFactory.CarriageReturn)
        || (
            trivia.GetStructure() is DirectiveTriviaSyntax directive
            && directive.EndOfDirectiveToken.TrailingTrivia is { Count: > 0 } trailing
            && trailing.Last()
                .IsEquivalentTo(SyntaxFactory.CarriageReturn)
        )
        || GetFinalDocumentationBreak(trivia) is { Text: "\r" };

    private static SyntaxToken? GetFinalDocumentationBreak(SyntaxTrivia trivia) =>
        trivia.GetStructure() is DocumentationCommentTriviaSyntax comment
        && comment.Content
            .LastOrDefault()
            ?.GetLastToken() is {
                RawKind: (int)SyntaxKind.XmlTextLiteralNewLineToken
            } finalBreak
        && finalBreak.Span.End == comment.EndOfComment.SpanStart
            ? finalBreak
            : null;

    private static SyntaxTrivia WithFinalBreak(SyntaxTrivia trivia, SyntaxTrivia newLine)
    {
        if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
        {
            return newLine;
        }

        if (GetFinalDocumentationBreak(trivia) is { } documentationBreak
            && trivia.GetStructure() is DocumentationCommentTriviaSyntax comment
        )
        {
            string text = newLine.ToFullString();

            return SyntaxFactory.Trivia(
                comment.ReplaceToken(
                    documentationBreak,
                    SyntaxFactory.Token(
                        documentationBreak.LeadingTrivia,
                        SyntaxKind.XmlTextLiteralNewLineToken,
                        text,
                        text,
                        documentationBreak.TrailingTrivia
                    )
                )
            );
        }

        if (trivia.GetStructure() is not DirectiveTriviaSyntax directive
            || directive.EndOfDirectiveToken.TrailingTrivia is not { Count: > 0 } trailing
            || trailing.Last() is not {
                RawKind: (int)SyntaxKind.EndOfLineTrivia
            } finalBreak
        )
        {
            return trivia;
        }

        SyntaxToken end = directive.EndOfDirectiveToken;

        return SyntaxFactory.Trivia(
            directive.ReplaceToken(
                end,
                end.WithTrailingTrivia(end.TrailingTrivia.Replace(finalBreak, newLine))
            )
        );
    }

    private static SyntaxTrivia ReindentDocumentationLines(
        SyntaxTrivia trivia,
        string expectedIndentation,
        CancellationToken cancellationToken
    )
    {
        string text = trivia.ToFullString();
        StringBuilder builder = new(text.Length + expectedIndentation.Length * 4);
        int position = 0;

        while (position < text.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();

            int lineEnd =
                text.IndexOfAny(
                    ['\r', '\n', '\u0085', '\u2028', '\u2029'],
                    position
                );

            if (lineEnd < 0)
            {
                _ = builder.Append(text, position, text.Length - position);
                break;
            }

            int nextLine =
                lineEnd
                + (
                    text[lineEnd] == '\r'
                    && lineEnd + 1 < text.Length
                    && text[lineEnd + 1] == '\n'
                        ? 2
                        : 1
                );

            _ = builder.Append(text, position, nextLine - position);

            int contentStart = nextLine;

            // Any C# whitespace, such as an em space, belongs to the line's indentation.
            while (
                contentStart < text.Length
                && SyntaxFacts.IsWhitespace(text[contentStart])
            )
            {
                contentStart++;
            }

            if (contentStart < text.Length)
            {
                _ = builder.Append(expectedIndentation);
            }

            position = contentStart;
        }

        string reindented = builder.ToString();

        return reindented == text
            ? trivia
            : SyntaxFactory.ParseLeadingTrivia(reindented)
                .First(static parsed => parsed.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia));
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
            || trivia.Kind() is not (
                SyntaxKind.MultiLineCommentTrivia
                or SyntaxKind.MultiLineDocumentationCommentTrivia
            )
            || !GapTable.ContainsLineBreak(trivia)
        )
        {
            return trivia;
        }

        // Rebuild leading whitespace on continuation lines while retaining their text, non-leading tabs,
        // blank lines, and original EOL bytes.
        string comment = trivia.ToFullString();
        SourceText text = SourceText.From(comment);
        StringBuilder result = new(comment.Length);
        bool changed = false;

        foreach (TextLine line in text.Lines)
        {
            cancellationToken.ThrowIfCancellationRequested();

            (uint indentationWidth, int contentStart) = text.MeasureLeadingIndentation(line.Span, indentSize);
            int indentation = (int)indentationWidth;

            // The caller places the first line. Whitespace-only interior lines keep their exact bytes.
            int expectedWidth = Math.Max(0, indentation + indentationDelta);

            if (line.Start == 0
                || contentStart == line.End
                || expectedWidth == indentation
            )
            {
                _ = result.Append(comment, line.Start, line.SpanIncludingLineBreak.Length);
                continue;
            }

            if (indentStyle == IndentStyle.Tab)
            {
                _ = result.Append('\t', expectedWidth / (int)indentSize);
                _ = result.Append(' ', expectedWidth % (int)indentSize);
            }
            else
            {
                _ = result.Append(' ', expectedWidth);
            }

            _ = result.Append(comment, contentStart, line.EndIncludingLineBreak - contentStart);
            changed = true;
        }

        if (!changed)
        {
            return trivia;
        }

        // A documentation comment is structured trivia; parse it back so it keeps its kind.
        return trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia)
            ? SyntaxFactory.ParseLeadingTrivia(result.ToString())
                .First(static parsed => parsed.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia))
            : SyntaxFactory.Comment(result.ToString());
    }

    private static bool IsWhitespaceOnly(SyntaxTriviaList trailing, SyntaxTriviaList leading)
    {
        foreach (SyntaxTrivia trivia in trailing)
        {
            if (!trivia.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                return false;
            }
        }

        foreach (SyntaxTrivia trivia in leading)
        {
            if (!trivia.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsCanonicalBrokenWhitespace(
        SyntaxTriviaList trailing,
        SyntaxTriviaList leading,
        SyntaxTrivia newLine,
        FormattingOptions options,
        uint codeIndent
    )
    {
        if (trailing.Count != 1
            || !trailing[0].IsKind(SyntaxKind.EndOfLineTrivia)
            || trailing[0].ToFullString() != newLine.ToFullString()
        )
        {
            return false;
        }

        if (codeIndent == 0)
        {
            return leading.Count == 0;
        }

        if (leading.Count != 1
            || !leading[0].IsKind(SyntaxKind.WhitespaceTrivia)
        )
        {
            return false;
        }

        string text = leading[0].ToFullString();

        char expectedChar =
            options.IndentStyle == IndentStyle.Tab
                ? '\t'
                : ' ';

        int expectedLength =
            options.IndentStyle == IndentStyle.Tab
                ? (int)codeIndent
                : (int)(codeIndent * options.IndentSize);

        if (text.Length != expectedLength)
        {
            return false;
        }

        for (int index = 0; index < text.Length; index++)
        {
            if (text[index] != expectedChar)
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsEndOfLine(SyntaxTrivia trivia) =>
        trivia.IsKind(SyntaxKind.EndOfLineTrivia)
        || trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
        || trivia.IsDirective;
}

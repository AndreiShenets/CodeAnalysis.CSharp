using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

/// <summary>
/// Width measurement over the current gap-table layout. Tabs count as <c>indent_size</c>, other characters as one
/// column, and every line break stops a scan. A bound node limits measurement to its own tokens, including the
/// leading indentation of its first token and the trailing trivia of its last.
/// </summary>
internal sealed partial class FormatContext
{
    /// <summary>
    /// Tests whether the line holding <paramref name="token"/> exceeds <c>max_line_length</c>. With
    /// <paramref name="bound"/>, only that node's part of the line counts.
    /// </summary>
    /// <example>At a maximum of 32, <c>record R</c> / <c>    : ILongMarkerA, ILongMarkerB;</c> measures the 33-column
    /// base-list line from its <c>:</c>: true.</example>
    internal bool IsMaxLineLengthExceeded(SyntaxToken token, SyntaxNode? bound = null)
    {
        if (token.RawKind == 0)
        {
            return false;
        }

        int index = _gaps.IndexOf(token);

        if (bound is null)
        {
            return
                MeasureLineWidth(index, backwards: true, -1, includeBoundaryTrivia: true)
                + MeasureLineWidth(index, backwards: false, -1, includeBoundaryTrivia: true)
                > Options.MaxLineLength;
        }

        return
            MeasureLineWidth(
                index,
                backwards: true,
                FirstIndex(bound),
                includeBoundaryTrivia: true
            )
            + MeasureLineWidth(
                index,
                backwards: false,
                LastIndex(bound),
                includeBoundaryTrivia: true
            )
            > Options.MaxLineLength;
    }

    /// <summary>
    /// Tests the bounded line from <paramref name="token"/>'s line start within <paramref name="bound"/> through
    /// <paramref name="last"/>, optionally adding the width of trailing comments kept after <paramref name="last"/>.
    /// </summary>
    internal bool IsMaxLineLengthExceeded(
        SyntaxToken token,
        SyntaxNode bound,
        SyntaxToken last,
        bool includeRetainedBoundaryTrivia = false
    )
    {
        int index = _gaps.IndexOf(token);
        bool bounded = last.RawKind != 0;
        int lastIndex = bounded ? _gaps.IndexOf(last) : LastIndex(bound);

        return
            MeasureLineWidth(
                index,
                backwards: true,
                FirstIndex(bound),
                includeBoundaryTrivia: true
            )
            + MeasureLineWidth(index, backwards: false, lastIndex, includeBoundaryTrivia: !bounded)
            + (
                includeRetainedBoundaryTrivia && bounded
                    ? GetRetainedBoundaryTriviaWidth(lastIndex)
                    : 0
            )
            > Options.MaxLineLength;
    }

    /// <summary>
    /// Tests the line of <paramref name="token"/> as if it started at <paramref name="lineIndentCount"/> levels:
    /// when the line starts inside <paramref name="bound"/>, its indentation is replaced by that level; otherwise
    /// the bounded measurement applies.
    /// </summary>
    internal bool IsMaxLineLengthExceeded(
        SyntaxToken token,
        SyntaxNode bound,
        uint lineIndentCount,
        SyntaxToken last = default,
        bool includeRetainedBoundaryTrivia = false
    )
    {
        bool boundedPrefix = last.RawKind != 0;

        int lastIndex =
            boundedPrefix
                ? _gaps.IndexOf(last)
                : LastIndex(bound);

        int tokenIndex = _gaps.IndexOf(token);
        int first = tokenIndex;
        int boundFirst = FirstIndex(bound);

        while (!GapTrivia.IsLeading(_gaps, first))
        {
            int previous = first - 1;

            if (previous < boundFirst
                || previous < 0
                || _gaps.CountBreaks(previous + 1, tokenIndex) > 0
                || _gaps.TokenHasBreak(previous)
            )
            {
                return boundedPrefix
                    ? IsMaxLineLengthExceeded(token, bound, last, includeRetainedBoundaryTrivia)
                    : IsMaxLineLengthExceeded(token, bound);
            }

            first = previous;
        }

        return
            (long)lineIndentCount * Options.IndentSize
            + MeasureLineWidth(
                first,
                backwards: false,
                lastIndex,
                includeBoundaryTrivia: !boundedPrefix
            )
            + (
                includeRetainedBoundaryTrivia && boundedPrefix
                    ? GetRetainedBoundaryTriviaWidth(lastIndex)
                    : 0
            )
            > Options.MaxLineLength;
    }

    /// <summary>
    /// Tests whether the code from <paramref name="first"/> through <paramref name="last"/> on one line, excluding
    /// indentation and outer trivia, is wider than <paramref name="limit"/>. The scan stops at a line break.
    /// </summary>
    internal bool IsSyntaxWidthExceeded(SyntaxToken first, SyntaxToken last, uint limit) =>
        GetSyntaxWidth(first, last) > limit;

    /// <summary>
    /// Returns the code width from <paramref name="first"/> through <paramref name="last"/>, or through the line end
    /// when <paramref name="last"/> is <see langword="default"/>, on one line.
    /// </summary>
    private long GetSyntaxWidth(SyntaxToken first, SyntaxToken last) =>
        MeasureLineWidth(
            _gaps.IndexOf(first),
            backwards: false,
            last.RawKind == 0 ? -1 : _gaps.IndexOf(last),
            includeBoundaryTrivia: false
        );

    /// <summary>
    /// Tests the code width of the tokens of <paramref name="node"/> that start on the line of
    /// <paramref name="target"/>, against <paramref name="limit"/>.
    /// </summary>
    internal bool IsSyntaxLineWidthExceeded(SyntaxNode node, SyntaxToken target, uint limit)
    {
        int index = _gaps.IndexOf(target);
        int first = Math.Max(FirstIndex(node), LineStartIndex(index));
        int last = Math.Min(LastIndex(node), LineEndIndex(index));

        return MeasureLineWidth(first, backwards: false, last, includeBoundaryTrivia: false) > limit;
    }

    /// <summary>
    /// Tests whether <paramref name="token"/> follows a narrow left part: the code before it on its line is at
    /// most one indentation level wide, so moving it gains no width.
    /// </summary>
    /// <example><c>ref int</c>, <c>long Name</c> with <c>indent_size = 4</c>: true for <c>int</c> and <c>Name</c>.
    /// </example>
    internal bool FollowsNarrowLeftPart(SyntaxToken token)
    {
        SyntaxToken previous = PreviousToken(token);

        if (previous.RawKind == 0
            || !OnSameLine(previous, token)
        )
        {
            return false;
        }

        int previousIndex = _gaps.IndexOf(previous);
        int lineStart = LineStartIndex(previousIndex);

        return
            MeasureLineWidth(
                lineStart,
                backwards: false,
                previousIndex,
                includeBoundaryTrivia: false
            )
            <= Options.IndentSize;
    }

    /// <summary>
    /// Tests whether <paramref name="token"/> starts exactly one indentation level after <paramref name="lineStart"/>
    /// on the same line.
    /// </summary>
    /// <example>For <c>if (a</c> with <c>indent_size = 4</c>, <c>a</c> starts one level after <c>if</c>: true.</example>
    internal bool StartsOneIndentLevelAfter(SyntaxToken token, SyntaxToken lineStart) =>
        OnSameLine(lineStart, token)
        && GetSyntaxWidth(lineStart, token) - GetSyntaxWidth(token, token) == Options.IndentSize;

    /// <summary>Returns the index of the first token starting on the line of the token at <paramref name="index"/>.</summary>
    private int LineStartIndex(int index)
    {
        while (
            index > 0
            && !_gaps.GapHasBreak(index)
            && !_gaps.TokenHasBreak(index - 1)
        )
        {
            index--;
        }

        return index;
    }

    /// <summary>Returns the index of the last token starting on the line of the token at <paramref name="index"/>.</summary>
    private int LineEndIndex(int index)
    {
        while (
            index + 1 < _gaps.Count
            && !_gaps.GapHasBreak(index + 1)
            && !_gaps.TokenHasBreak(index)
        )
        {
            index++;
        }

        return index;
    }

    private int FirstIndex(SyntaxNode node) => _gaps.IndexOf(node.GetFirstToken(includeZeroWidth: true));

    private int LastIndex(SyntaxNode node) => _gaps.IndexOf(node.GetLastToken(includeZeroWidth: true));

    private long GetRetainedBoundaryTriviaWidth(int tokenIndex)
    {
        List<SyntaxTrivia> gap = [];
        SyntaxTriviaList trailing = _gaps.GetTrailing(tokenIndex);
        bool trailingBreak = false;

        foreach (SyntaxTrivia trivia in trailing)
        {
            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                trailingBreak = true;
                break;
            }

            gap.Add(trivia);
        }

        int trailingGap = _gaps.GetTrailingGapIndex(tokenIndex);

        if (trailingGap < _gaps.Count && !trailingBreak)
        {
            foreach (SyntaxTrivia trivia in _gaps.GetLeading(trailingGap))
            {
                if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    break;
                }

                gap.Add(trivia);
            }
        }

        int lastNonWhitespace = gap.Count - 1;

        while (
            lastNonWhitespace >= 0
            && gap[lastNonWhitespace].IsKind(SyntaxKind.WhitespaceTrivia)
        )
        {
            lastNonWhitespace--;
        }

        long width = 0;

        for (int index = 0; index <= lastNonWhitespace; index++)
        {
            if (
                AddTextWidth(
                    gap[index].ToFullString(),
                    backwards: false,
                    ref width
                )
            )
            {
                break;
            }
        }

        return width;
    }

    /// <summary>
    /// Measures from a token to the line's start (backwards) or end (forwards), stopping at a line break or at the
    /// boundary token. The target's leading trivia belongs to the backward scan; its text and trailing trivia to the
    /// forward scan.
    /// </summary>
    private long MeasureLineWidth(int token, bool backwards, int boundary, bool includeBoundaryTrivia)
    {
        long width = 0;
        bool first = true;

        while (token >= 0 && token < _gaps.Count)
        {
            CancellationToken.ThrowIfCancellationRequested();

            bool lineEnded =
                backwards
                    ?
                        (
                            !first
                            && AddTriviaWidth(
                                _gaps.GetTrailing(token),
                                backwards: true,
                                ref width
                            )
                        )
                        || (
                            !first
                            && AddTextWidth(
                                _gaps.GetTokenText(token),
                                backwards: true,
                                ref width
                            )
                        )
                        || (
                            (includeBoundaryTrivia || token != boundary)
                            && AddTriviaWidth(
                                _gaps.GetLeading(token),
                                backwards: true,
                                ref width
                            )
                        )
                    :
                        (
                            !first
                            && AddTriviaWidth(
                                _gaps.GetLeading(token),
                                backwards: false,
                                ref width
                            )
                        )
                        || AddTextWidth(
                            _gaps.GetTokenText(token),
                            backwards: false,
                            ref width
                        )
                        || (
                            (includeBoundaryTrivia || token != boundary)
                            && AddTriviaWidth(
                                _gaps.GetTrailing(token),
                                backwards: false,
                                ref width
                            )
                        );

            if (lineEnded || token == boundary)
            {
                break;
            }

            first = false;
            token += backwards ? -1 : 1;
        }

        return width;
    }

    private bool AddTriviaWidth(SyntaxTriviaList triviaList, bool backwards, ref long width)
    {
        for (int offset = 0; offset < triviaList.Count; offset++)
        {
            SyntaxTrivia trivia = triviaList[backwards ? triviaList.Count - 1 - offset : offset];

            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia)
                || AddTextWidth(trivia.ToFullString(), backwards, ref width)
            )
            {
                return true;
            }
        }

        return false;
    }

    private bool AddTextWidth(string text, bool backwards, ref long width)
    {
        for (int offset = 0; offset < text.Length; offset++)
        {
            char character = text[backwards ? text.Length - 1 - offset : offset];

            if (GapTable.IsLineBreak(character))
            {
                return true;
            }

            width += character == '\t' ? Options.IndentSize : 1;
        }

        return false;
    }
}

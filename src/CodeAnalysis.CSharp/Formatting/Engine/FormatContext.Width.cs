using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

/// <summary>
/// Width measurement over the current gap-table layout. Tabs count as <c>indent_size</c>, other characters as one
/// column, and every line break stops a scan. A bound node limits measurement to its own tokens, including the
/// leading indentation of its first token and the trailing trivia of its last.
/// </summary>
/// <remarks>
/// A line scan sees a sibling of the measured token's ancestors that a width reduction made multiline from one line
/// as it was written: reductions apply to the earlier part first, so a later part measures the line before that
/// reduction. Joins, placement and chain hop breaks stay visible.
/// </remarks>
/// <example>For the argument list of <c>Create&lt;int, string&gt;(1, "a")</c>, the line still holds the compact type
/// arguments after they chopped.</example>
internal sealed partial class FormatContext
{
    private (SyntaxNode? Perspective, int Version, List<(int First, int Last)>? Hidden) _widthView;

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

        int index = Gaps.IndexOf(token);

        if (bound is null)
        {
            return MeasureLineWidth(index, backwards: true, -1, includeBoundaryTrivia: true)
                + MeasureLineWidth(index, backwards: false, -1, includeBoundaryTrivia: true)
                > Options.MaxLineLength;
        }

        return MeasureLineWidth(index, backwards: true, FirstIndex(bound), includeBoundaryTrivia: true)
            + MeasureLineWidth(index, backwards: false, LastIndex(bound), includeBoundaryTrivia: true)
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
        int index = Gaps.IndexOf(token);
        bool bounded = last.RawKind != 0;
        int lastIndex = bounded ? Gaps.IndexOf(last) : LastIndex(bound);

        return MeasureLineWidth(index, backwards: true, FirstIndex(bound), includeBoundaryTrivia: true)
            + MeasureLineWidth(index, backwards: false, lastIndex, includeBoundaryTrivia: !bounded)
            + (includeRetainedBoundaryTrivia && bounded ? GetRetainedBoundaryTriviaWidth(lastIndex) : 0)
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
        int lastIndex = boundedPrefix ? Gaps.IndexOf(last) : LastIndex(bound);
        int tokenIndex = Gaps.IndexOf(token);
        int first = tokenIndex;
        int boundFirst = FirstIndex(bound);

        while (!GapTrivia.IsLeading(Gaps, first))
        {
            int previous = first - 1;

            if (previous < boundFirst || previous < 0 || Gaps.CountBreaks(previous + 1, tokenIndex) > 0 || Gaps.TokenHasBreak(previous))
            {
                return boundedPrefix
                    ? IsMaxLineLengthExceeded(token, bound, last, includeRetainedBoundaryTrivia)
                    : IsMaxLineLengthExceeded(token, bound);
            }

            first = previous;
        }

        return (long)lineIndentCount * Options.IndentSize
            + MeasureLineWidth(first, backwards: false, lastIndex, includeBoundaryTrivia: !boundedPrefix)
            + (includeRetainedBoundaryTrivia && boundedPrefix ? GetRetainedBoundaryTriviaWidth(lastIndex) : 0)
            > Options.MaxLineLength;
    }

    /// <summary>
    /// Tests the line that the range from <paramref name="first"/> through <paramref name="last"/> will occupy once
    /// its whitespace-only breaks join with their owners' separators.
    /// </summary>
    /// <example>For <c>bool a = o is int</c> / <c>k;</c> from <c>=</c> through <c>k</c>, the joined line
    /// <c>"        bool a = o is int k;"</c> is 27 columns: true at a maximum of 26.</example>
    internal bool IsJoinedMaxLineLengthExceeded(SyntaxToken first, SyntaxToken last, SyntaxNode? bound = null)
    {
        int firstIndex = Gaps.IndexOf(first);
        int lastIndex = Gaps.IndexOf(last);
        long lastTextWidth = TextWidth(Gaps.GetTokenText(lastIndex));

        if (bound is null)
        {
            return MeasureLineWidth(firstIndex, backwards: true, -1, includeBoundaryTrivia: true)
                + GetJoinedSyntaxWidth(firstIndex, lastIndex, long.MaxValue)
                + MeasureLineWidth(lastIndex, backwards: false, -1, includeBoundaryTrivia: true)
                - lastTextWidth
                > Options.MaxLineLength;
        }

        return MeasureLineWidth(firstIndex, backwards: true, FirstIndex(bound), includeBoundaryTrivia: true)
            + GetJoinedSyntaxWidth(firstIndex, lastIndex, long.MaxValue)
            + MeasureLineWidth(lastIndex, backwards: false, LastIndex(bound), includeBoundaryTrivia: true)
            - lastTextWidth
            > Options.MaxLineLength;
    }

    /// <summary>Tests the prefix of a joined range: the line before <paramref name="first"/> plus the joined range.</summary>
    internal bool IsJoinedPrefixMaxLineLengthExceeded(SyntaxToken first, SyntaxToken last)
    {
        int firstIndex = Gaps.IndexOf(first);

        return MeasureLineWidth(firstIndex, backwards: true, -1, includeBoundaryTrivia: true)
            + GetJoinedSyntaxWidth(firstIndex, Gaps.IndexOf(last), long.MaxValue)
            > Options.MaxLineLength;
    }

    /// <summary>
    /// Returns the joined range covering <paramref name="token"/>'s line and <paramref name="joiningPart"/>, or null
    /// when they are not on one line.
    /// </summary>
    internal (SyntaxToken First, SyntaxToken Last)? GetJoinedPartLineRange(SyntaxToken token, SyntaxNode joiningPart)
    {
        SyntaxToken partFirst = joiningPart.GetFirstToken();
        SyntaxToken partLast = joiningPart.GetLastToken();

        return token.SpanStart < partFirst.SpanStart
            ? OnSameLine(token, partFirst)
                ? (token, partLast)
                : null
            : token.SpanStart <= partLast.SpanStart
                ? (partFirst, partLast)
                : OnSameLine(partLast, token)
                    ? (partFirst, token)
                    : null;
    }

    /// <summary>Tests the joined line of a part within a bound, or null when the token and part do not share it.</summary>
    internal bool? IsJoinedPartLineExceeded(SyntaxToken token, SyntaxNode joiningPart, SyntaxNode bound) =>
        GetJoinedPartLineRange(token, joiningPart) is { } joined
            ? IsJoinedMaxLineLengthExceeded(joined.First, joined.Last, bound)
            : null;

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
    internal long GetSyntaxWidth(SyntaxToken first, SyntaxToken last) =>
        MeasureLineWidth(
            Gaps.IndexOf(first),
            backwards: false,
            last.RawKind == 0 ? -1 : Gaps.IndexOf(last),
            includeBoundaryTrivia: false
        );

    /// <summary>Tests the code width of a range as if its whitespace-only breaks were joined.</summary>
    internal bool IsJoinedSyntaxWidthExceeded(SyntaxToken first, SyntaxToken last, uint limit) =>
        GetJoinedSyntaxWidth(Gaps.IndexOf(first), Gaps.IndexOf(last), limit) > limit;

    /// <summary>
    /// Tests the code width of the tokens of <paramref name="node"/> that start on the line of
    /// <paramref name="target"/>, against <paramref name="limit"/>.
    /// </summary>
    internal bool IsSyntaxLineWidthExceeded(SyntaxNode node, SyntaxToken target, uint limit)
    {
        int index = Gaps.IndexOf(target);
        int first = Math.Max(FirstIndex(node), LineStartIndex(index));
        int last = Math.Min(LastIndex(node), LineEndIndex(index));

        return MeasureLineWidth(first, backwards: false, last, includeBoundaryTrivia: false) > limit;
    }

    /// <summary>
    /// Tests the joined code width of the node's tokens from the line of <paramref name="first"/> through the line
    /// of <paramref name="last"/>, against <paramref name="limit"/>.
    /// </summary>
    internal bool IsJoinedSyntaxLineWidthExceeded(SyntaxNode node, SyntaxToken first, SyntaxToken last, uint limit)
    {
        int lineFirst = Math.Max(FirstIndex(node), LineStartIndex(Gaps.IndexOf(first)));
        int lineLast = Math.Min(LastIndex(node), LineEndIndex(Gaps.IndexOf(last)));

        return GetJoinedSyntaxWidth(lineFirst, lineLast, limit) > limit;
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

        if (previous.RawKind == 0 || !OnSameLine(previous, token))
        {
            return false;
        }

        int previousIndex = Gaps.IndexOf(previous);
        int lineStart = GetWidthLineStartIndex(previousIndex);

        return MeasureLineWidth(lineStart, backwards: false, previousIndex, includeBoundaryTrivia: false)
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

    /// <summary>
    /// Returns the index of the first token on the line of the token at <paramref name="index"/>, with reduced
    /// siblings as written.
    /// </summary>
    private int GetWidthLineStartIndex(int index)
    {
        List<(int First, int Last)>? hidden = GetReducedSiblings();

        while (index > 0 && !Gaps.TokenHasBreak(index - 1) && !HasWidthBreak(index, hidden))
        {
            index--;
        }

        return index;
    }

    private bool HasWidthBreak(int gapIndex, List<(int First, int Last)>? hidden)
    {
        if (hidden is null)
        {
            return Gaps.GapHasBreak(gapIndex);
        }

        foreach (SyntaxTriviaList side in (SyntaxTriviaList[])[GetWidthGapTrailing(gapIndex, hidden), GetWidthLeading(gapIndex, hidden)])
        {
            foreach (SyntaxTrivia trivia in side)
            {
                if (trivia.IsKind(SyntaxKind.EndOfLineTrivia) || GapTable.ContainsLineBreak(trivia))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Returns the index of the first token starting on the line of the token at <paramref name="index"/>.</summary>
    private int LineStartIndex(int index)
    {
        while (index > 0 && !Gaps.GapHasBreak(index) && !Gaps.TokenHasBreak(index - 1))
        {
            index--;
        }

        return index;
    }

    /// <summary>Returns the index of the last token starting on the line of the token at <paramref name="index"/>.</summary>
    private int LineEndIndex(int index)
    {
        while (index + 1 < Gaps.Count && !Gaps.GapHasBreak(index + 1) && !Gaps.TokenHasBreak(index))
        {
            index++;
        }

        return index;
    }

    private int FirstIndex(SyntaxNode node) => Gaps.IndexOf(node.GetFirstToken(includeZeroWidth: true));

    private int LastIndex(SyntaxNode node) => Gaps.IndexOf(node.GetLastToken(includeZeroWidth: true));

    private long GetRetainedBoundaryTriviaWidth(int tokenIndex)
    {
        List<SyntaxTrivia> gap = [];
        SyntaxTriviaList trailing = Gaps.GetTrailing(tokenIndex);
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

        int trailingGap = Gaps.GetTrailingGapIndex(tokenIndex);

        if (trailingGap < Gaps.Count && !trailingBreak)
        {
            foreach (SyntaxTrivia trivia in Gaps.GetLeading(trailingGap))
            {
                if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    break;
                }

                gap.Add(trivia);
            }
        }

        int lastNonWhitespace = gap.Count - 1;

        while (lastNonWhitespace >= 0 && gap[lastNonWhitespace].IsKind(SyntaxKind.WhitespaceTrivia))
        {
            lastNonWhitespace--;
        }

        long width = 0;

        for (int index = 0; index <= lastNonWhitespace; index++)
        {
            if (AddTextWidth(gap[index].ToFullString(), backwards: false, ref width))
            {
                break;
            }
        }

        return width;
    }

    private long GetJoinedSyntaxWidth(int first, int last, long stopAfter)
    {
        long width = 0;

        for (int current = first; current < Gaps.Count;)
        {
            CancellationToken.ThrowIfCancellationRequested();

            _ = AddTextWidth(Gaps.GetTokenText(current), backwards: false, ref width);

            if (current == last || width > stopAfter)
            {
                break;
            }

            int next = current + 1;

            width += JoinedGapWidth(next);
            current = next;
        }

        return width;
    }

    /// <summary>The width a gap takes once joined: its owner's separator when whitespace-only, else its trivia text.</summary>
    private long JoinedGapWidth(int gapIndex)
    {
        if (Gaps.IsEmptyGap(gapIndex))
        {
            return 0;
        }

        if (GapTrivia.IsWhitespaceOnlyGap(Gaps, gapIndex))
        {
            return Gaps.GetRecordedSeparatorWidth(gapIndex) == 0 ? 0 : 1;
        }

        long width = 0;

        foreach (SyntaxTrivia trivia in Gaps.GetGapTrailing(gapIndex))
        {
            AddJoinedTriviaWidth(trivia, ref width);
        }

        foreach (SyntaxTrivia trivia in Gaps.GetLeading(gapIndex))
        {
            AddJoinedTriviaWidth(trivia, ref width);
        }

        return width;
    }

    private void AddJoinedTriviaWidth(SyntaxTrivia trivia, ref long width)
    {
        if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
        {
            return;
        }

        foreach (char character in trivia.ToFullString())
        {
            width += character switch
            {
                '\r' or '\n' or '\u0085' or '\u2028' or '\u2029' => 0,
                '\t' => Options.IndentSize,
                _ => 1
            };
        }
    }

    /// <summary>
    /// Measures from a token to the line's start (backwards) or end (forwards), stopping at a line break or at the
    /// boundary token. The target's leading trivia belongs to the backward scan; its text and trailing trivia to the
    /// forward scan. A whitespace-only gap between two measured tokens counts at the width inline spacing will set,
    /// so a parent measures its line as its children's spacing will leave it.
    /// </summary>
    private long MeasureLineWidth(int token, bool backwards, int boundary, bool includeBoundaryTrivia)
    {
        long width = 0;
        bool first = true;
        List<(int First, int Last)>? hidden = GetReducedSiblings();

        while (token >= 0 && token < Gaps.Count)
        {
            CancellationToken.ThrowIfCancellationRequested();

            bool lineEnded =
                backwards
                    ? (!first && AddTriviaWidth(GetWidthTrailing(token, hidden), backwards: true, ref width))
                        || (!first && AddTextWidth(Gaps.GetTokenText(token), backwards: true, ref width))
                        || (
                            (includeBoundaryTrivia || token != boundary)
                            && AddTriviaWidth(GetWidthLeading(token, hidden), backwards: true, ref width)
                        )
                    : (!first && AddTriviaWidth(GetWidthLeading(token, hidden), backwards: false, ref width))
                        || AddTextWidth(Gaps.GetTokenText(token), backwards: false, ref width)
                        || (
                            (includeBoundaryTrivia || token != boundary)
                            && AddTriviaWidth(GetWidthTrailing(token, hidden), backwards: false, ref width)
                        );

            if (lineEnded || token == boundary)
            {
                break;
            }

            first = false;

            int gap = backwards ? token : token + 1;

            if (gap > 0 && gap < Gaps.Count)
            {
                width += GetInlineSpacingWidthChange(gap, hidden);
            }

            token += backwards ? -1 : 1;
        }

        return width;
    }

    /// <summary>
    /// Returns how much a whitespace-only gap's width changes once inline spacing sets its recorded separator.
    /// </summary>
    private long GetInlineSpacingWidthChange(int gapIndex, List<(int First, int Last)>? hidden)
    {
        if (Gaps.GetRecordedSeparatorWidth(gapIndex) is not int separator)
        {
            return 0;
        }

        long current = 0;

        foreach (SyntaxTriviaList side in (SyntaxTriviaList[])[GetWidthGapTrailing(gapIndex, hidden), GetWidthLeading(gapIndex, hidden)])
        {
            foreach (SyntaxTrivia trivia in side)
            {
                if (!trivia.IsKind(SyntaxKind.WhitespaceTrivia))
                {
                    return 0;
                }

                _ = AddTextWidth(trivia.ToFullString(), backwards: false, ref current);
            }
        }

        return separator - current;
    }

    /// <summary>Returns a token's leading trivia, as written inside a reduced sibling.</summary>
    private SyntaxTriviaList GetWidthLeading(int token, List<(int First, int Last)>? hidden)
    {
        if (hidden is not null)
        {
            foreach ((int first, int last) in hidden)
            {
                if (token > first && token <= last)
                {
                    return Gaps[token].LeadingTrivia;
                }
            }
        }

        return Gaps.GetLeading(token);
    }

    /// <summary>The trailing side of a gap: its owner's trailing trivia, past the empty gaps of zero-width tokens.</summary>
    private SyntaxTriviaList GetWidthGapTrailing(int gapIndex, List<(int First, int Last)>? hidden) =>
        Gaps.GetGapTrailingOwner(gapIndex) is int owner and >= 0 ? GetWidthTrailing(owner, hidden) : default;

    /// <summary>Returns a token's trailing trivia, as written inside a reduced sibling.</summary>
    private SyntaxTriviaList GetWidthTrailing(int token, List<(int First, int Last)>? hidden)
    {
        if (hidden is not null)
        {
            foreach ((int first, int last) in hidden)
            {
                if (token >= first && token < last)
                {
                    return Gaps[token].TrailingTrivia;
                }
            }
        }

        return Gaps.GetTrailing(token);
    }

    /// <summary>
    /// Returns the token ranges of the reduced siblings of <see cref="Perspective"/> and its ancestors on their
    /// lines: siblings written on one line that now span lines without breaking a chain hop.
    /// </summary>
    private List<(int First, int Last)>? GetReducedSiblings()
    {
        if (Perspective is not { } perspective || !Gaps.HasEdits)
        {
            return null;
        }

        if (_widthView.Perspective == perspective && _widthView.Version == Gaps.Version)
        {
            return _widthView.Hidden;
        }

        List<(int First, int Last)>? hidden = null;
        SyntaxNodeOrToken path = perspective;

        for (SyntaxNode? parent = perspective.Parent; parent is not null; path = parent, parent = parent.Parent)
        {
            ChildSyntaxList children = parent.ChildNodesAndTokens();
            int ordinal = GetChildOrdinal(children, path);
            SyntaxNodeOrToken neighbor = path;

            for (int index = ordinal - 1;
                index >= 0 && ExtendsLine(children[index], neighbor, children[index], ref hidden);
                index--)
            {
                neighbor = children[index];
            }

            neighbor = path;

            for (int index = ordinal + 1;
                index < children.Count && ExtendsLine(neighbor, children[index], children[index], ref hidden);
                index++)
            {
                neighbor = children[index];
            }
        }

        _widthView = (perspective, Gaps.Version, hidden);

        return hidden;
    }

    /// <summary>
    /// Tests whether the line continues from <paramref name="left"/> into <paramref name="right"/> and through
    /// <paramref name="candidate"/>, the one of them farther from the measured token, collecting it when reduced.
    /// </summary>
    private bool ExtendsLine(
        SyntaxNodeOrToken left,
        SyntaxNodeOrToken right,
        SyntaxNodeOrToken candidate,
        ref List<(int First, int Last)>? hidden
    )
    {
        if (left.Span.IsEmpty || right.Span.IsEmpty)
        {
            return true;
        }

        int leftLast = Gaps.IndexOf(LastToken(left));
        int rightFirst = Gaps.IndexOf(FirstToken(right));

        if (Gaps.CountBreaks(leftLast + 1, rightFirst) > 0 || Gaps.TokenHasBreak(leftLast))
        {
            return false;
        }

        if (candidate.AsNode() is not { } node)
        {
            return true;
        }

        int first = Gaps.IndexOf(node.GetFirstToken());
        int last = Gaps.IndexOf(node.GetLastToken());

        if (first == last || Gaps.CountBreaks(first + 1, last) == 0)
        {
            return true;
        }

        if (IsWrittenMultiline(node) || BreaksChainHop(first, last))
        {
            return false;
        }

        (hidden ??= []).Add((first, last));

        return true;
    }

    private static bool IsWrittenMultiline(SyntaxNode node)
    {
        FileLinePositionSpan span = node.SyntaxTree.GetLineSpan(node.Span);

        return span.StartLinePosition.Line != span.EndLinePosition.Line;
    }

    /// <summary>Tests whether a chain hop's operator, or a <c>!</c> before one, leads its line within a range.</summary>
    private bool BreaksChainHop(int first, int last)
    {
        for (int index = first + 1; index <= last; index++)
        {
            SyntaxToken token = Gaps[index];

            bool leadsHop =
                (
                    token.Parent is MemberAccessExpressionSyntax
                        or ConditionalAccessExpressionSyntax
                        or MemberBindingExpressionSyntax
                    && token.Kind() is SyntaxKind.DotToken or SyntaxKind.QuestionToken or SyntaxKind.MinusGreaterThanToken
                )
                || (
                    token.IsKind(SyntaxKind.ExclamationToken)
                    && token.Parent is PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } bang
                    && bang.Parent is MemberAccessExpressionSyntax or ConditionalAccessExpressionSyntax
                );

            if (leadsHop && (Gaps.GapHasBreak(index) || Gaps.TokenHasBreak(index - 1)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Returns the position of a direct child among its parent's nodes and tokens.</summary>
    private static int GetChildOrdinal(ChildSyntaxList children, SyntaxNodeOrToken child)
    {
        int low = 0;
        int high = children.Count - 1;

        while (low < high)
        {
            int middle = (low + high + 1) / 2;

            if (children[middle].FullSpan.Start <= child.FullSpan.Start)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        // Zero-width children share a start; settle on the exact child.
        while (low > 0 && children[low] != child)
        {
            low--;
        }

        return low;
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

    private long TextWidth(string text)
    {
        long width = 0;

        _ = AddTextWidth(text, backwards: false, ref width);

        return width;
    }
}

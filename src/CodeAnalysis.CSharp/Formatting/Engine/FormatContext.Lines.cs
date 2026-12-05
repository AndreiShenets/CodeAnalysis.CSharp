using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

/// <summary>
/// Line queries over the current layout: whether parts share a line, span lines or lead their line, and whether the
/// gap between two parts is whitespace only, holds a comment, or keeps them apart.
/// </summary>
internal sealed partial class FormatContext
{
    /// <summary>
    /// Tests whether the end of <paramref name="left"/> and the start of <paramref name="right"/> share a line in the
    /// current layout. Breaks inside either token do not count; breaks in every gap and token between them do.
    /// </summary>
    /// <example>In <c>M(</c> / <c>a)</c>: <c>(</c> and <c>a</c> false; <c>a</c> and <c>)</c> true.</example>
    internal bool OnSameLine(SyntaxToken left, SyntaxToken right) =>
        left.RawKind == 0
        || right.RawKind == 0
        || Gaps.OnSameLine(Gaps.IndexOf(left), Gaps.IndexOf(right));

    /// <summary>
    /// Tests whether the end of <paramref name="left"/> and the start of <paramref name="right"/> share a line both as
    /// authored and in the current layout: a break the Join stage removed still separates them.
    /// </summary>
    /// <example>In <c>M(a</c> / <c>, b)</c>: <c>a</c> and <c>,</c> false even after the comma joins.</example>
    internal bool StayedOnSameLine(SyntaxToken left, SyntaxToken right) =>
        left.RawKind == 0
        || right.RawKind == 0
        || (
            OnSameLine(left, right)
            && Gaps.WereOnSameLine(Gaps.IndexOf(left), Gaps.IndexOf(right))
        );

    /// <summary>Tests whether a part ends on the line where the next part starts.</summary>
    internal bool OnSameLine(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
        OnSameLine(LastToken(left), FirstToken(right));

    /// <summary>Tests whether a part's span covers more than one line in the current layout.</summary>
    /// <example><c>M(a, b)</c>: false; <c>M(</c> / <c>a)</c>: true.</example>
    internal bool IsMultiline(SyntaxNodeOrToken part)
    {
        if (part.IsToken)
        {
            return part.AsToken().RawKind != 0 && Gaps.TokenHasBreak(Gaps.IndexOf(part.AsToken()));
        }

        SyntaxToken first = FirstToken(part);
        SyntaxToken last = LastToken(part);

        return first.RawKind != 0
            && last.RawKind != 0
            && Gaps.SpansLines(Gaps.IndexOf(first), Gaps.IndexOf(last));
    }

    /// <summary>Tests whether the text from <paramref name="first"/> through <paramref name="last"/> spans lines.</summary>
    internal bool SpansLines(SyntaxToken first, SyntaxToken last) =>
        first.RawKind != 0
        && last.RawKind != 0
        && Gaps.SpansLines(Gaps.IndexOf(first), Gaps.IndexOf(last));

    /// <summary>
    /// Tests whether a part starts its line with only whitespace before it on that line (the strict leading test).
    /// A comment before it on the same line makes it inline.
    /// </summary>
    /// <example><c>using System;</c> has a leading <c>using</c> but an inline <c>;</c>.</example>
    internal bool IsLeading(SyntaxNodeOrToken part)
    {
        SyntaxToken first = FirstToken(part);

        return first.RawKind != 0 && GapTrivia.IsLeading(Gaps, Gaps.IndexOf(first));
    }

    /// <summary>
    /// Tests whether a part is the first code on its line: no code token precedes it on that line. Comments do
    /// not count, so <c>/* c */ x</c> on its own line is line-leading code.
    /// </summary>
    internal bool IsLineLeading(SyntaxNodeOrToken part)
    {
        SyntaxToken first = FirstToken(part);

        if (first.RawKind == 0)
        {
            return false;
        }

        SyntaxToken previous = PreviousToken(first);

        return previous.RawKind == 0 || !OnSameLine(previous, first);
    }

    /// <summary>Returns the first code token on the line holding <paramref name="token"/>.</summary>
    /// <example>For <c>CompareTo</c> in <c>value</c> / <c>.CompareTo // guard</c>, returns the dot.</example>
    internal SyntaxToken GetLineLeadingToken(SyntaxToken token)
    {
        SyntaxToken leading = token;

        for (
            SyntaxToken previous = PreviousToken(leading);
            previous.RawKind != 0 && OnSameLine(previous, leading);
            previous = PreviousToken(leading)
        )
        {
            leading = previous;
        }

        return leading;
    }

    /// <summary>
    /// Tests whether a gap holds only whitespace and line breaks, so a join may remove it.
    /// </summary>
    internal bool IsWhitespaceOnlyGap(SyntaxNodeOrToken left, SyntaxNodeOrToken right)
    {
        int gapIndex = GapIndexBetween(left, right);

        return gapIndex >= 0 && GapTrivia.IsWhitespaceOnlyGap(Gaps, gapIndex);
    }

    /// <summary>
    /// Tests whether two parts on different lines stay apart: their gap is frozen or carries protective trivia, so
    /// no whitespace-only join can bring them together.
    /// </summary>
    /// <example><c>a // keep</c> / <c>b</c>: true. <c>a</c> / <c>b</c>: false. <c>a b</c>: false.</example>
    internal bool StaysSeparated(SyntaxNodeOrToken first, SyntaxNodeOrToken second)
    {
        SyntaxToken firstEnd = LastToken(first);
        SyntaxToken secondStart = FirstToken(second);

        if (OnSameLine(firstEnd, secondStart))
        {
            return false;
        }

        int gapIndex = Gaps.IndexOf(secondStart);

        return Gaps.IsFrozenGap(gapIndex) || !GapTrivia.IsWhitespaceOnlyGap(Gaps, gapIndex);
    }

    /// <summary>Tests whether a part has non-whitespace trivia in its own leading trivia list.</summary>
    internal bool HasCommentInGap(SyntaxToken left, SyntaxToken right)
    {
        foreach (SyntaxTrivia trivia in GetTrailingTrivia(left))
        {
            if (trivia.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia)
            {
                return true;
            }
        }

        foreach (SyntaxTrivia trivia in GetLeadingTrivia(right))
        {
            if (trivia.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia)
            {
                return true;
            }
        }

        return false;
    }
}

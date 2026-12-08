using System;
using System.Collections.Generic;
using System.Diagnostics;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

/// <summary>
/// Gap and token writes: boundary layouts, separated-list chopping, whitespace-only joins, blank lines,
/// leading-trivia reindentation, inline separators and token text. Frozen gaps keep their suppressed text, and each
/// real change bumps <see cref="GapTable.Version"/>, which invalidates the width and multiline memos.
/// </summary>
internal sealed partial class FormatContext
{
    /// <summary>
    /// Places <paramref name="right"/> after <paramref name="left"/> for a selected boundary layout, rewriting only
    /// the gap between them. Returns true when the gap changed.
    /// </summary>
    /// <example>With <c>Structural(1, breakRequired: true)</c> from <c>)</c> to <c>{</c>:
    /// <c>void M() { }</c> becomes <c>void M()</c> / <c>    { }</c>.</example>
    internal bool ReformatBoundary(SyntaxNodeOrToken left, SyntaxNodeOrToken right, BoundaryLayout layout)
    {
        int gapIndex = GapIndexBetween(left, right);

        if (gapIndex < 0)
        {
            return false;
        }

        (SyntaxTriviaList trailing, SyntaxTriviaList leading) =
            GapTrivia.ReformatBoundary(_gaps, gapIndex, layout, Options, _newLine, CancellationToken);

        return WriteGap(gapIndex, trailing, leading);
    }

    /// <summary>Places each adjacent pair of parts with one layout; see <see cref="ReformatBoundary"/>.</summary>
    internal bool ReformatBoundaries(IReadOnlyList<SyntaxNodeOrToken> parts, BoundaryLayout layout)
    {
        bool changed = false;

        for (int index = 1; index < parts.Count; index++)
        {
            changed |= ReformatBoundary(parts[index - 1], parts[index], layout);
        }

        return changed;
    }

    /// <summary>Places each adjacent pair of list members with one layout.</summary>
    internal bool ReformatBoundaries<TMember>(SyntaxList<TMember> parts, BoundaryLayout layout)
        where TMember : SyntaxNode
    {
        bool changed = false;

        for (int index = 1; index < parts.Count; index++)
        {
            changed |= ReformatBoundary(parts[index - 1], parts[index], layout);
        }

        return changed;
    }

    /// <summary>Places each adjacent pair of a node sequence with one layout.</summary>
    internal bool ReformatBoundaries(IEnumerable<SyntaxNode> parts, BoundaryLayout layout)
    {
        bool changed = false;
        SyntaxNode? previous = null;

        foreach (SyntaxNode part in parts)
        {
            if (previous is not null)
            {
                changed |= ReformatBoundary(previous, part, layout);
            }

            previous = part;
        }

        return changed;
    }

    /// <summary>
    /// Places a delimited separated list: entries and separators at <paramref name="indentCount"/> + 1, the closer at
    /// <paramref name="indentCount"/>; expansion requires breaks before entries and the closer, not before separators.
    /// Standalone interior comments use <paramref name="indentCount"/> + 1, even before the closer.
    /// </summary>
    /// <example>For <c>M(int first,</c> / <c>int second)</c> at level 1, expanded:
    /// <code>
    ///     void M(
    ///         int first,
    ///         int second
    ///     ) { }
    /// </code></example>
    internal bool ReformatSeparatedList(
        SyntaxToken opener,
        SyntaxNodeOrTokenList entriesAndSeparators,
        SyntaxToken closer,
        uint indentCount,
        bool expanded
    )
    {
        bool changed = false;
        SyntaxNodeOrToken previous = opener;

        for (int index = 0; index < entriesAndSeparators.Count; index++)
        {
            CancellationToken.ThrowIfCancellationRequested();

            SyntaxNodeOrToken child = entriesAndSeparators[index];

            bool preserveBlankLine =
                expanded
                && index >= 2
                && child.IsNode
                && (
                    IsMultilineAttributedEntry(entriesAndSeparators[index - 2])
                    || IsMultilineAttributedEntry(child)
                );

            BoundaryLayout layout =
                preserveBlankLine
                    ? BoundaryLayout.BetweenStatements(indentCount + 1)
                    : BoundaryLayout
                        .Attached(indentCount + 1, expanded && child.IsNode)
                        .WithCommentIndent(indentCount + 1);

            changed |= ReformatBoundary(previous, child, layout);
            previous = child;
        }

        changed |=
            ReformatBoundary(
                previous,
                closer,
                BoundaryLayout.Attached(indentCount, expanded)
                    .WithCommentIndent(indentCount + 1)
            );

        if (expanded)
        {
            changed |= EnsureBlankLinesAroundMultilineAttributedEntries(entriesAndSeparators);
        }

        return changed;
    }

    private bool EnsureBlankLinesAroundMultilineAttributedEntries(SyntaxNodeOrTokenList entriesAndSeparators)
    {
        bool changed = false;

        for (int index = 0; index + 2 < entriesAndSeparators.Count; index += 2)
        {
            SyntaxNodeOrToken left = entriesAndSeparators[index];
            SyntaxNodeOrToken comma = entriesAndSeparators[index + 1];
            SyntaxNodeOrToken right = entriesAndSeparators[index + 2];

            if (IsMultilineAttributedEntry(left)
                || IsMultilineAttributedEntry(right)
            )
            {
                changed |= EnsureBlankLines(comma, right);
            }
        }

        return changed;
    }

    private bool IsMultilineAttributedEntry(SyntaxNodeOrToken entry) =>
        entry.AsNode() is { } node
        && node.GetAttributeLists().Count > 0
        && WillBeMultiline(node, includeWidth: true);

    /// <summary>
    /// Joins a separated whitespace-only gap with a separator. Inline gaps and gaps with protective trivia stay.
    /// Returns true when the gap was joined.
    /// </summary>
    /// <example>With one space, <c>=&gt;</c> / <c>0;</c> becomes <c>=&gt; 0;</c>;
    /// <c>=&gt; // why</c> / <c>0;</c> stays.</example>
    private bool JoinWhitespaceOnly(SyntaxNodeOrToken left, SyntaxNodeOrToken right, SyntaxTriviaList separator)
    {
        int gapIndex = GapIndexBetween(left, right);

        if (gapIndex < 0)
        {
            return false;
        }

        return GapTrivia.JoinWhitespaceOnly(_gaps, gapIndex, separator) is { } joined
            && WriteGap(gapIndex, joined.Trailing, joined.Leading);
    }

    /// <summary>Joins a separated whitespace-only gap with an inline separator.</summary>
    internal bool JoinWhitespaceOnly(SyntaxNodeOrToken left, SyntaxNodeOrToken right, InlineSeparator separator) =>
        JoinWhitespaceOnly(left, right, separator.ToTrivia());

    /// <summary>Tests whether a whitespace-only join of the gap before <paramref name="right"/> is possible.</summary>
    internal bool CanJoin(SyntaxNodeOrToken right)
    {
        SyntaxToken following = FirstToken(right);

        if (following.RawKind == 0)
        {
            return false;
        }

        int gapIndex = _gaps.IndexOf(following);

        return _gaps.GapHasBreak(gapIndex)
            && !_gaps.IsFrozenGap(gapIndex)
            && GapTrivia.IsWhitespaceOnlyGap(_gaps, gapIndex);
    }

    /// <summary>
    /// Ensures at least one blank line in an already broken gap, keeping leading comment groups with the following
    /// part and directive groups separated.
    /// </summary>
    internal bool EnsureBlankLines(SyntaxNodeOrToken left, SyntaxNodeOrToken right)
    {
        int gapIndex = GapIndexBetween(left, right);

        if (gapIndex < 0)
        {
            return false;
        }

        (SyntaxTriviaList trailing, SyntaxTriviaList leading) =
            GapTrivia.EnsureBlankLines(
                _gaps,
                gapIndex,
                _gaps.GetGapTrailing(gapIndex),
                _gaps.GetLeading(gapIndex),
                _newLine,
                CancellationToken
            );

        return WriteGap(gapIndex, trailing, leading);
    }

    /// <summary>
    /// Reindents a part's standalone leading comments at <paramref name="commentIndentCount"/> and its first token at
    /// <paramref name="codeIndentCount"/>, changing only the part's own leading trivia.
    /// </summary>
    private bool ReformatLeadingTrivia(SyntaxNodeOrToken part, uint commentIndentCount, uint codeIndentCount)
    {
        SyntaxToken first = FirstToken(part);

        if (first.RawKind == 0)
        {
            return false;
        }

        int index = _gaps.IndexOf(first);

        SyntaxTriviaList leading =
            GapTrivia.ReformatLeadingTrivia(
                _gaps,
                index,
                Options.GetIndentation(commentIndentCount),
                Options.GetIndentation(codeIndentCount),
                Options.IndentStyle,
                Options.IndentSize,
                _newLine,
                CancellationToken
            );

        return WriteGap(index, _gaps.GetGapTrailing(index), leading);
    }

    /// <summary>Reindents a part's leading comments and first token at one level.</summary>
    internal bool ReformatLeadingTrivia(SyntaxNodeOrToken part, uint indentCount) =>
        ReformatLeadingTrivia(part, indentCount, indentCount);

    /// <summary>
    /// Moves the whitespace-only break between a prefix and the token after it before the prefix, joining them with
    /// <paramref name="separator"/>.
    /// </summary>
    /// <example><c>a?</c> / <c>.b</c> becomes <c>a</c> / <c>?.b</c>; with one space, <c>T :</c> / <c>class</c>
    /// becomes <c>T</c> / <c>: class</c>.</example>
    internal void MoveBreakBefore(
        SyntaxToken prefix,
        SyntaxToken following,
        InlineSeparator separator = InlineSeparator.None
    )
    {
        int prefixIndex = _gaps.IndexOf(prefix);

        if (_gaps.IsFrozenGap(prefixIndex)
            || !CanJoin(following)
        )
        {
            return;
        }

        // A prefix already leading its line has the break before it; only the break after it is joined.
        bool prefixLeads = IsLineLeading(prefix);

        SyntaxTriviaList trailing =
            _gaps.GetGapTrailing(prefixIndex)
                .AddRange(GetTrailingTrivia(prefix))
                .AddRange(GetLeadingTrivia(following));

        if (JoinWhitespaceOnly(prefix, following, separator)
            && !prefixLeads
        )
        {
            _ = _gaps.WriteGap(prefixIndex, trailing, GetLeadingTrivia(prefix));
        }
    }

    /// <summary>Replaces a token's text, as value-preserving raw-string reindentation does.</summary>
    internal bool WriteTokenText(SyntaxToken token, string text) => _gaps.WriteTokenText(_gaps.IndexOf(token), text);

    /// <summary>
    /// Stage 1: sets each same-line whitespace-only gap between the node's direct parts to the separator selected
    /// for that pair.
    /// </summary>
    /// <example>With a one-space selection for <c>(int a,int b)</c>'s comma/entry pair, the list becomes
    /// <c>(int a, int b)</c>.</example>
    internal void SetOwnedInlineSpacing(
        SyntaxNode node,
        Func<SyntaxNodeOrToken, SyntaxNodeOrToken, InlineSeparator?> separatorFor
    )
    {
        SyntaxNodeOrToken? previous = null;

        foreach (SyntaxNodeOrToken child in node.ChildNodesAndTokens())
        {
            if (child.Span.IsEmpty)
            {
                continue;
            }

            if (previous is { } left
                && separatorFor(left, child) is { } separator
            )
            {
                SetInlineSeparator(LastToken(left), FirstToken(child), separator);
            }

            previous = child;
        }
    }

    /// <summary>Sets one same-line whitespace-only gap to a separator.</summary>
    internal bool SetInlineSeparator(SyntaxToken left, SyntaxToken right, InlineSeparator separator)
    {
        if (left.RawKind == 0 || right.RawKind == 0)
        {
            return false;
        }

        int gapIndex = _gaps.IndexOf(right);

        if (_gaps.IsFrozenGap(gapIndex)
            || _gaps.GapHasBreak(gapIndex)
        )
        {
            return false;
        }

        SyntaxTriviaList trailing = _gaps.GetGapTrailing(gapIndex);
        SyntaxTriviaList leading = _gaps.GetLeading(gapIndex);

        foreach (SyntaxTrivia trivia in trailing)
        {
            if (!trivia.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.WhitespaceTrivia))
            {
                return false;
            }
        }

        foreach (SyntaxTrivia trivia in leading)
        {
            if (!trivia.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.WhitespaceTrivia))
            {
                return false;
            }
        }

        // A single one-character whitespace trivia can still be a tab; equivalence compares kind and text.
        bool alreadySet =
            leading.Count == 0
            && (
                separator == InlineSeparator.Space
                    ? trailing.Count == 1
                        && trailing[0].IsEquivalentTo(Microsoft.CodeAnalysis.CSharp.SyntaxFactory.Space)
                    : trailing.Count == 0
            );

        return !alreadySet
            && WriteGap(gapIndex, separator.ToTrivia(), default);
    }

    private bool WriteGap(int gapIndex, SyntaxTriviaList trailing, SyntaxTriviaList leading) =>
        _gaps.IsFrozenGap(gapIndex)
            ? _gaps.WriteFrozenBoundary(gapIndex, trailing, leading)
            : _gaps.WriteGap(gapIndex, trailing, leading);

    /// <summary>Returns the index of the gap between two adjacent parts, or -1 when the right part has no token.</summary>
    private int GapIndexBetween(SyntaxNodeOrToken left, SyntaxNodeOrToken right)
    {
        SyntaxToken following = FirstToken(right);

        if (following.RawKind == 0)
        {
            return -1;
        }

        int gapIndex = _gaps.IndexOf(following);

        Debug.Assert(
            left.RawKind == 0
            || LastToken(left).RawKind == 0
            || IndexOfLast(left) == gapIndex - 1
            || IsZeroWidthBetween(left, gapIndex),
            "Boundary parts must be adjacent."
        );

        return gapIndex;
    }

    private int IndexOfLast(SyntaxNodeOrToken part) => _gaps.IndexOf(LastToken(part));

    private bool IsZeroWidthBetween(SyntaxNodeOrToken left, int gapIndex)
    {
        for (int index = IndexOfLast(left) + 1; index < gapIndex; index++)
        {
            if (!_gaps[index].Span.IsEmpty)
            {
                return false;
            }
        }

        return true;
    }
}

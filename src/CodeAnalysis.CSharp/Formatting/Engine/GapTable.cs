using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

/// <summary>
/// Flat token stream with a mutable trivia overlay over an unmodified, connected syntax tree.
/// Gap <c>i</c> lies before token <c>i</c>: the trailing trivia of token <c>i - 1</c> plus the leading trivia of
/// token <c>i</c>; gap 0 is the file's leading trivia. Writers replace either side of a gap; the tree never changes.
/// A zero-width token without trivia, such as an omitted array size, has an empty gap: the next gap's trailing side
/// is the trailing trivia of the last token before it, so <c>[, // keep</c> / <c>,]</c> has one gap between commas.
/// </summary>
/// <remarks>
/// Tokens are collected once with an explicit stack, so lookups and neighbors are O(1). A Fenwick tree over line
/// breaks answers same-line and multiline queries in O(log N). Every real edit bumps <see cref="Version"/>, which
/// width-sensitive memos use for invalidation. Frozen gaps and tokens (compile errors, suppressed regions) are
/// precomputed and enforced here for every writer.
/// </remarks>
internal sealed class GapTable
{
    private readonly Entry[] _entries;
    private readonly Dictionary<SyntaxToken, int> _indexes;
    private readonly int[] _tree;
    private HashSet<SyntaxNode>? _frozenNodes;
    private List<UndoEntry>? _undo;

    internal GapTable(SyntaxNode root, CancellationToken cancellationToken)
    {
        Root = root;
        _entries = CollectEntries(root, cancellationToken);
        _indexes = new Dictionary<SyntaxToken, int>(_entries.Length);
        _tree = new int[_entries.Length * 2 + 1];

        int trailingOwner = -1;

        for (int index = 0; index < _entries.Length; index++)
        {
            ref Entry entry = ref _entries[index];
            bool empty = IsEmptyGap(index);

            _indexes[entry.Token] = index;
            entry.TrailingOwner = empty ? -1 : trailingOwner;
            trailingOwner = empty ? trailingOwner : index;
        }

        // Gap breaks read the trailing owner, so they follow the owner pass.
        for (int index = 0; index < _entries.Length; index++)
        {
            ref Entry entry = ref _entries[index];

            entry.GapBreak = ComputeGapBreak(index);
            entry.AuthoredGapBreak = entry.GapBreak;
        }

        // Linear Fenwick construction over items: gap i at 2i, token i at 2i + 1 (1-based storage).
        for (int item = 0; item < _entries.Length * 2; item++)
        {
            ref Entry entry = ref _entries[item >> 1];

            int value =
                (item & 1) == 0
                    ? (entry.GapBreak ? 1 : 0)
                    : (entry.TokenBreak ? 1 : 0);

            int position = item + 1;
            _tree[position] += value;

            int parent = position + (position & -position);

            if (parent < _tree.Length)
            {
                _tree[parent] += _tree[position];
            }
        }
    }

    internal SyntaxNode Root { get; }

    internal int Count => _entries.Length;

    /// <summary>Monotonic edit counter; increments on every write that changes a gap's or token's text.</summary>
    internal int Version { get; private set; }

    internal bool HasEdits => Version > 0;

    internal SyntaxToken this[int index] => _entries[index].Token;

    internal int IndexOf(SyntaxToken token) =>
        _indexes.TryGetValue(token, out int index)
            ? index
            : throw new ArgumentException("The token does not belong to the formatted tree.", nameof(token));

    internal bool TryGetIndex(SyntaxToken token, out int index) => _indexes.TryGetValue(token, out index);

    /// <summary>
    /// Returns <c>node.GetFirstToken()</c> by position in O(log N); Roslyn walks the node's left spine, which is
    /// as deep as a long left-nested operator chain.
    /// </summary>
    internal SyntaxToken GetFirstToken(SyntaxNode node)
    {
        int end = node.FullSpan.End;

        for (int index = FindFirstStartingAtOrAfter(node.FullSpan.Start);
            index < _entries.Length && _entries[index].Token.FullSpan.End <= end;
            index++)
        {
            if (!_entries[index].Token.Span.IsEmpty)
            {
                return _entries[index].Token;
            }
        }

        // Not in this table, such as structured trivia, or no token with text.
        return node.GetFirstToken();
    }

    /// <summary>Returns <c>node.GetLastToken()</c> by position in O(log N).</summary>
    internal SyntaxToken GetLastToken(SyntaxNode node)
    {
        int start = node.FullSpan.Start;

        for (int index = FindFirstEndingAfter(node.FullSpan.End) - 1;
            index >= 0 && _entries[index].Token.FullSpan.Start >= start;
            index--)
        {
            if (!_entries[index].Token.Span.IsEmpty)
            {
                return _entries[index].Token;
            }
        }

        return node.GetLastToken();
    }

    private int FindFirstStartingAtOrAfter(int position)
    {
        int low = 0;
        int high = _entries.Length;

        while (low < high)
        {
            int middle = low + (high - low) / 2;

            if (_entries[middle].Token.FullSpan.Start < position)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    private int FindFirstEndingAfter(int position)
    {
        int low = 0;
        int high = _entries.Length;

        while (low < high)
        {
            int middle = low + (high - low) / 2;

            if (_entries[middle].Token.FullSpan.End <= position)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    internal SyntaxTriviaList GetLeading(int tokenIndex) => _entries[tokenIndex].Leading;

    internal SyntaxTriviaList GetTrailing(int tokenIndex) => _entries[tokenIndex].Trailing;

    /// <summary>
    /// Returns the trailing side of gap <paramref name="gapIndex"/>; gap 0 and the empty gap of a zero-width token
    /// have none.
    /// </summary>
    internal SyntaxTriviaList GetGapTrailing(int gapIndex) =>
        _entries[gapIndex].TrailingOwner is int owner and >= 0 ? _entries[owner].Trailing : default;

    /// <summary>
    /// Returns the token whose trailing trivia is the trailing side of gap <paramref name="gapIndex"/>, or -1 when
    /// it has none.
    /// </summary>
    internal int GetGapTrailingOwner(int gapIndex) => _entries[gapIndex].TrailingOwner;

    /// <summary>
    /// Returns the gap holding a token's trailing trivia: the next gap, past the empty gaps of zero-width tokens.
    /// </summary>
    /// <example>In <c>[,</c> / <c>,]</c>, the first comma's trailing trivia is in the gap before the second comma,
    /// not in the empty gap of the omitted size between them.</example>
    internal int GetTrailingGapIndex(int tokenIndex)
    {
        int gapIndex = tokenIndex + 1;

        while (gapIndex < _entries.Length && IsEmptyGap(gapIndex))
        {
            gapIndex++;
        }

        return gapIndex;
    }

    /// <summary>Tests whether gap <paramref name="gapIndex"/> is the empty gap of a zero-width token.</summary>
    internal bool IsEmptyGap(int gapIndex) => _entries[gapIndex].Token.FullSpan.IsEmpty && gapIndex + 1 < _entries.Length;

    internal string GetTokenText(int tokenIndex) => _entries[tokenIndex].TokenText ?? _entries[tokenIndex].Token.Text;

    internal bool GapHasBreak(int gapIndex) => _entries[gapIndex].GapBreak;

    internal bool TokenHasBreak(int tokenIndex) => _entries[tokenIndex].TokenBreak;

    internal void MarkFrozen(bool[] frozenGaps, bool[] frozenTokens, HashSet<SyntaxNode> frozenNodes)
    {
        for (int index = 0; index < _entries.Length; index++)
        {
            ref Entry entry = ref _entries[index];

            entry.FrozenGap = frozenGaps[index];
            entry.FrozenToken = frozenTokens[index];
        }

        _frozenNodes = frozenNodes;
    }

    /// <summary>Tests whether a node is kept as written with its whole subtree.</summary>
    internal bool IsFrozenNode(SyntaxNode node) => _frozenNodes is not null && _frozenNodes.Contains(node);

    internal bool IsFrozenGap(int gapIndex) => _entries[gapIndex].FrozenGap;

    internal bool IsFrozenToken(int tokenIndex) => _entries[tokenIndex].FrozenToken;

    /// <summary>
    /// Replaces both sides of a gap. Frozen gaps ignore writes. Returns true when either side's text changed.
    /// </summary>
    internal bool WriteGap(int gapIndex, SyntaxTriviaList trailing, SyntaxTriviaList leading) =>
        !IsFrozenGap(gapIndex) && !IsEmptyGap(gapIndex) && WriteGapCore(gapIndex, trailing, leading);

    /// <summary>
    /// Replaces both sides of a frozen gap with trivia that keeps its suppressed part verbatim: only the active
    /// trivia after a <c>#pragma warning restore</c>, or the line endings around the region, differ.
    /// </summary>
    internal bool WriteFrozenBoundary(int gapIndex, SyntaxTriviaList trailing, SyntaxTriviaList leading) =>
        !IsEmptyGap(gapIndex) && WriteGapCore(gapIndex, trailing, leading);

    private bool WriteGapCore(int gapIndex, SyntaxTriviaList trailing, SyntaxTriviaList leading)
    {
        bool changed = false;
        ref Entry gap = ref _entries[gapIndex];
        int owner = gap.TrailingOwner;
        SyntaxTriviaList oldTrailing = GetGapTrailing(gapIndex);
        SyntaxTriviaList oldLeading = gap.Leading;

        if (owner >= 0 && !SameText(_entries[owner].Trailing, trailing))
        {
            _entries[owner].Trailing = trailing;
            changed = true;
        }

        if (!SameText(gap.Leading, leading))
        {
            gap.Leading = leading;
            changed = true;
        }

        if (changed)
        {
            _undo?.Add(new UndoEntry(gapIndex, IsToken: false, oldTrailing, oldLeading, null));
            Version++;
            UpdateGapBreak(gapIndex);
        }

        return changed;
    }

    /// <summary>Overrides a token's text, as raw-string indentation does. Frozen tokens ignore writes.</summary>
    internal bool WriteTokenText(int tokenIndex, string text)
    {
        if (IsFrozenToken(tokenIndex) || GetTokenText(tokenIndex) == text)
        {
            return false;
        }

        _undo?.Add(new UndoEntry(tokenIndex, IsToken: true, default, default, _entries[tokenIndex].TokenText));
        SetTokenText(tokenIndex, text == _entries[tokenIndex].Token.Text ? null : text);

        return true;
    }

    /// <summary>
    /// Starts or continues recording writes so they can be rolled back, and returns the position to roll back to.
    /// </summary>
    internal int Checkpoint()
    {
        _undo ??= [];

        return _undo.Count;
    }

    /// <summary>Tests whether the text differs from its state at <paramref name="checkpoint"/>.</summary>
    internal bool HasChangesSince(int checkpoint)
    {
        if (_undo is null)
        {
            return false;
        }

        HashSet<(int, bool)> seen = [];

        for (int position = checkpoint; position < _undo.Count; position++)
        {
            UndoEntry entry = _undo[position];

            if (!seen.Add((entry.Index, entry.IsToken)))
            {
                continue;
            }

            bool differs =
                entry.IsToken
                    ? GetTokenText(entry.Index) != (entry.TokenText ?? _entries[entry.Index].Token.Text)
                    : !SameText(entry.Trailing, GetGapTrailing(entry.Index))
                        || !SameText(entry.Leading, _entries[entry.Index].Leading);

            if (differs)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Adds each gap or token written after <paramref name="checkpoint"/> to <paramref name="written"/>.</summary>
    internal void CollectWritesSince(int checkpoint, HashSet<(int Index, bool IsToken)> written)
    {
        if (_undo is null)
        {
            return;
        }

        for (int position = checkpoint; position < _undo.Count; position++)
        {
            UndoEntry entry = _undo[position];

            _ = written.Add((entry.Index, entry.IsToken));
        }
    }

    /// <summary>Tests whether any of <paramref name="written"/> now differs from the source text.</summary>
    internal bool DiffersFromSource(HashSet<(int Index, bool IsToken)> written)
    {
        foreach ((int index, bool isToken) in written)
        {
            ref Entry entry = ref _entries[index];

            bool differs =
                isToken
                    ? entry.TokenText is not null
                    : !SameText(entry.Token.LeadingTrivia, entry.Leading)
                        || (
                            entry.TrailingOwner is int owner and >= 0
                            && !SameText(_entries[owner].Token.TrailingTrivia, _entries[owner].Trailing)
                        );

            if (differs)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Restores every write recorded after <paramref name="checkpoint"/>, latest first.</summary>
    internal void Rollback(int checkpoint)
    {
        if (_undo is null || _undo.Count == checkpoint)
        {
            return;
        }

        for (int position = _undo.Count - 1; position >= checkpoint; position--)
        {
            UndoEntry entry = _undo[position];

            if (entry.IsToken)
            {
                SetTokenText(entry.Index, entry.TokenText);
                continue;
            }

            if (_entries[entry.Index].TrailingOwner is int owner and >= 0)
            {
                _entries[owner].Trailing = entry.Trailing;
            }

            _entries[entry.Index].Leading = entry.Leading;
            UpdateGapBreak(entry.Index);
        }

        _undo.RemoveRange(checkpoint, _undo.Count - checkpoint);
        Version++;
    }

    private void SetTokenText(int tokenIndex, string? text)
    {
        ref Entry entry = ref _entries[tokenIndex];

        entry.TokenText = text;
        Version++;

        bool hasBreak = ContainsLineBreak(GetTokenText(tokenIndex));

        if (hasBreak != entry.TokenBreak)
        {
            entry.TokenBreak = hasBreak;
            Update(tokenIndex * 2 + 1, hasBreak ? 1 : -1);
        }
    }

    /// <summary>Records the inline separator the gap's owner selected in Stage 1, including for cross-line gaps.</summary>
    internal void RecordSeparator(int gapIndex, bool space) =>
        _entries[gapIndex].Separator = space ? InlineSeparatorRecord.Space : InlineSeparatorRecord.None;

    /// <summary>Returns the recorded separator width (0 or 1), or null when no owner selected one.</summary>
    internal int? GetRecordedSeparatorWidth(int gapIndex) =>
        _entries[gapIndex].Separator switch
        {
            InlineSeparatorRecord.Space => 1,
            InlineSeparatorRecord.None => 0,
            _ => null
        };

    /// <summary>Counts line breaks in the items from gap <paramref name="firstGap"/> through gap <paramref name="lastGap"/>,
    /// including every token strictly between them.</summary>
    internal int CountBreaks(int firstGap, int lastGap) =>
        lastGap < firstGap
            ? 0
            : Prefix(lastGap * 2) - Prefix(firstGap * 2 - 1);

    /// <summary>Tests whether two tokens share a line: no break in any gap or token strictly between their texts.</summary>
    internal bool OnSameLine(int left, int right)
    {
        if (left == right)
        {
            return true;
        }

        if (left > right)
        {
            (left, right) = (right, left);
        }

        return CountBreaks(left + 1, right) == 0;
    }

    /// <summary>
    /// Tests whether two tokens shared a line in the original source, before any write: no authored break in any gap
    /// or token strictly between their texts.
    /// </summary>
    internal bool WereOnSameLine(int left, int right)
    {
        if (left > right)
        {
            (left, right) = (right, left);
        }

        for (int index = left + 1; index <= right; index++)
        {
            ref Entry entry = ref _entries[index];

            if (entry.AuthoredGapBreak || (index < right && ContainsLineBreak(entry.Token.Text)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Tests whether the text from token <paramref name="first"/> through <paramref name="last"/> spans lines.</summary>
    internal bool SpansLines(int first, int last)
    {
        if (last < first)
        {
            return false;
        }

        // Items from token 'first' (2*first+1) through token 'last' (2*last+1).
        return Prefix(last * 2 + 1) - Prefix(first * 2) > 0;
    }

    /// <summary>
    /// Returns one sorted, non-overlapping text change per gap or token whose final text differs from the source.
    /// </summary>
    internal List<TextChange> GetChanges()
    {
        List<TextChange> changes = [];

        for (int index = 0; index < _entries.Length; index++)
        {
            ref Entry entry = ref _entries[index];
            SyntaxToken token = entry.Token;
            int owner = entry.TrailingOwner;
            SyntaxTriviaList originalTrailing = owner >= 0 ? _entries[owner].Token.TrailingTrivia : default;

            if (!SameText(originalTrailing, GetGapTrailing(index)) || !SameText(token.LeadingTrivia, entry.Leading))
            {
                int start = owner >= 0 ? _entries[owner].Token.Span.End : token.FullSpan.Start;
                string text = GetGapTrailing(index).ToFullString() + entry.Leading.ToFullString();

                changes.Add(new TextChange(TextSpan.FromBounds(start, token.SpanStart), text));
            }

            if (entry.TokenText is { } tokenText)
            {
                changes.Add(new TextChange(token.Span, tokenText));
            }
        }

        // The file's final trailing trivia belongs to the end-of-file token, which has none; nothing follows it.
        return changes;
    }

    private static bool ContainsLineBreak(string text)
    {
        foreach (char character in text)
        {
            if (IsLineBreak(character))
            {
                return true;
            }
        }

        return false;
    }

    internal static bool IsLineBreak(char character) => character is '\r' or '\n' or '\u0085' or '\u2028' or '\u2029';

    /// <summary>Tests whether a trivia's text contains a line break, including a directive's own terminator.</summary>
    internal static bool ContainsLineBreak(SyntaxTrivia trivia) =>
        trivia.Kind() switch
        {
            SyntaxKind.EndOfLineTrivia => true,
            SyntaxKind.WhitespaceTrivia => false,
            SyntaxKind.SingleLineCommentTrivia => false,
            _ => ContainsLineBreak(trivia.ToFullString())
        };

    private static bool SameText(SyntaxTriviaList left, SyntaxTriviaList right)
    {
        if (left == right)
        {
            return true;
        }

        if (left.Count == right.Count)
        {
            bool identical = true;

            for (int index = 0; index < left.Count; index++)
            {
                if (left[index] != right[index])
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

        return left.FullSpan.Length == right.FullSpan.Length
            && string.Equals(left.ToFullString(), right.ToFullString(), StringComparison.Ordinal);
    }

    /// <summary>Collects the tokens in order with their original trivia and token breaks.</summary>
    private static Entry[] CollectEntries(SyntaxNode root, CancellationToken cancellationToken)
    {
        List<Entry> entries = new(256);
        Stack<SyntaxNodeOrToken> stack = new();
        stack.Push(root);

        while (stack.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            SyntaxNodeOrToken item = stack.Pop();

            if (item.IsToken)
            {
                SyntaxToken token = item.AsToken();

                entries.Add(
                    new Entry
                    {
                        Token = token,
                        Leading = token.LeadingTrivia,
                        Trailing = token.TrailingTrivia,
                        TokenBreak = ContainsLineBreak(token.Text)
                    }
                );

                continue;
            }

            ChildSyntaxList children = item.AsNode()!.ChildNodesAndTokens();

            for (int index = children.Count - 1; index >= 0; index--)
            {
                stack.Push(children[index]);
            }
        }

        return [.. entries];
    }

    private bool ComputeGapBreak(int gapIndex)
    {
        foreach (SyntaxTrivia trivia in GetGapTrailing(gapIndex))
        {
            if (ContainsLineBreak(trivia))
            {
                return true;
            }
        }

        foreach (SyntaxTrivia trivia in _entries[gapIndex].Leading)
        {
            if (ContainsLineBreak(trivia))
            {
                return true;
            }
        }

        return false;
    }

    private void UpdateGapBreak(int gapIndex)
    {
        bool hasBreak = ComputeGapBreak(gapIndex);

        ref Entry entry = ref _entries[gapIndex];

        if (hasBreak == entry.GapBreak)
        {
            return;
        }

        entry.GapBreak = hasBreak;
        Update(gapIndex * 2, hasBreak ? 1 : -1);
    }

    private void Update(int item, int delta)
    {
        for (int position = item + 1; position < _tree.Length; position += position & -position)
        {
            _tree[position] += delta;
        }
    }

    /// <summary>Sums items 0 through <paramref name="item"/> inclusive.</summary>
    private int Prefix(int item)
    {
        int sum = 0;

        for (int position = item + 1; position > 0; position -= position & -position)
        {
            sum += _tree[position];
        }

        return sum;
    }

    /// <summary>
    /// Token <c>i</c> and gap <c>i</c> before it: the token, its current trivia and text override, the token whose
    /// trailing trivia opens the gap, line-break flags mirrored in the Fenwick tree, the separator Stage 1 selected,
    /// and frozen flags.
    /// </summary>
    private struct Entry
    {
        internal SyntaxToken Token;
        internal SyntaxTriviaList Leading;
        internal SyntaxTriviaList Trailing;
        internal string? TokenText;
        internal int TrailingOwner;
        internal InlineSeparatorRecord Separator;
        internal bool TokenBreak;
        internal bool GapBreak;
        internal bool AuthoredGapBreak;
        internal bool FrozenGap;
        internal bool FrozenToken;
    }

    private enum InlineSeparatorRecord : byte
    {
        Unknown,
        None,
        Space
    }

    private readonly record struct UndoEntry(
        int Index,
        bool IsToken,
        SyntaxTriviaList Trailing,
        SyntaxTriviaList Leading,
        string? TokenText
    );
}

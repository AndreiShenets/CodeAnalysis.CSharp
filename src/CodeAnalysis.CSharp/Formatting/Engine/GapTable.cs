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
    private readonly SyntaxToken[] _tokens;
    private readonly Dictionary<SyntaxToken, int> _indexes;
    private readonly SyntaxTriviaList[] _leading;
    private readonly SyntaxTriviaList[] _trailing;
    private readonly int[] _trailingOwners;
    private readonly bool[] _tokenBreaks;
    private readonly bool[] _gapBreaks;
    private readonly int[] _tree;
    private readonly string?[] _tokenTexts;
    private readonly InlineSeparatorRecord[] _separators;
    private bool[]? _frozenGaps;
    private bool[]? _frozenTokens;
    private HashSet<SyntaxNode>? _frozenNodes;
    private List<UndoEntry>? _undo;

    internal GapTable(SyntaxNode root, CancellationToken cancellationToken)
    {
        Root = root;
        _tokens = CollectTokens(root, cancellationToken);
        _indexes = new Dictionary<SyntaxToken, int>(_tokens.Length);
        _leading = new SyntaxTriviaList[_tokens.Length];
        _trailing = new SyntaxTriviaList[_tokens.Length];
        _tokenBreaks = new bool[_tokens.Length];
        _trailingOwners = new int[_tokens.Length];
        _gapBreaks = new bool[_tokens.Length];
        _tree = new int[_tokens.Length * 2 + 1];
        _tokenTexts = new string?[_tokens.Length];
        _separators = new InlineSeparatorRecord[_tokens.Length];

        for (int index = 0; index < _tokens.Length; index++)
        {
            SyntaxToken token = _tokens[index];

            _indexes[token] = index;
            _leading[index] = token.LeadingTrivia;
            _trailing[index] = token.TrailingTrivia;
            _tokenBreaks[index] = ContainsLineBreak(token.Text);
        }

        int trailingOwner = -1;

        for (int index = 0; index < _tokens.Length; index++)
        {
            bool empty = _tokens[index].FullSpan.IsEmpty && index + 1 < _tokens.Length;

            _trailingOwners[index] = empty ? -1 : trailingOwner;
            trailingOwner = empty ? trailingOwner : index;
        }

        for (int index = 0; index < _tokens.Length; index++)
        {
            _gapBreaks[index] = ComputeGapBreak(index);
        }

        // Linear Fenwick construction over items: gap i at 2i, token i at 2i + 1 (1-based storage).
        for (int item = 0; item < _tokens.Length * 2; item++)
        {
            int value =
                (item & 1) == 0
                    ? (_gapBreaks[item >> 1] ? 1 : 0)
                    : (_tokenBreaks[item >> 1] ? 1 : 0);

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

    internal int Count => _tokens.Length;

    /// <summary>Monotonic edit counter; increments on every write that changes a gap's or token's text.</summary>
    internal int Version { get; private set; }

    internal bool HasEdits => Version > 0;

    internal SyntaxToken this[int index] => _tokens[index];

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
            index < _tokens.Length && _tokens[index].FullSpan.End <= end;
            index++)
        {
            if (!_tokens[index].Span.IsEmpty)
            {
                return _tokens[index];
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
            index >= 0 && _tokens[index].FullSpan.Start >= start;
            index--)
        {
            if (!_tokens[index].Span.IsEmpty)
            {
                return _tokens[index];
            }
        }

        return node.GetLastToken();
    }

    private int FindFirstStartingAtOrAfter(int position)
    {
        int low = 0;
        int high = _tokens.Length;

        while (low < high)
        {
            int middle = low + (high - low) / 2;

            if (_tokens[middle].FullSpan.Start < position)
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
        int high = _tokens.Length;

        while (low < high)
        {
            int middle = low + (high - low) / 2;

            if (_tokens[middle].FullSpan.End <= position)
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

    internal SyntaxTriviaList GetLeading(int tokenIndex) => _leading[tokenIndex];

    internal SyntaxTriviaList GetTrailing(int tokenIndex) => _trailing[tokenIndex];

    /// <summary>
    /// Returns the trailing side of gap <paramref name="gapIndex"/>; gap 0 and the empty gap of a zero-width token
    /// have none.
    /// </summary>
    internal SyntaxTriviaList GetGapTrailing(int gapIndex) =>
        _trailingOwners[gapIndex] is int owner and >= 0 ? _trailing[owner] : default;

    /// <summary>Tests whether gap <paramref name="gapIndex"/> is the empty gap of a zero-width token.</summary>
    private bool IsEmptyGap(int gapIndex) => _tokens[gapIndex].FullSpan.IsEmpty && gapIndex + 1 < _tokens.Length;

    internal string GetTokenText(int tokenIndex) => _tokenTexts[tokenIndex] ?? _tokens[tokenIndex].Text;

    internal bool HasTokenTextOverride(int tokenIndex) => _tokenTexts[tokenIndex] is not null;

    internal bool GapHasBreak(int gapIndex) => _gapBreaks[gapIndex];

    internal bool TokenHasBreak(int tokenIndex) => _tokenBreaks[tokenIndex];

    internal void MarkFrozen(bool[] frozenGaps, bool[] frozenTokens, HashSet<SyntaxNode> frozenNodes)
    {
        _frozenGaps = frozenGaps;
        _frozenTokens = frozenTokens;
        _frozenNodes = frozenNodes;
    }

    /// <summary>Tests whether a node is kept as written with its whole subtree.</summary>
    internal bool IsFrozenNode(SyntaxNode node) => _frozenNodes is not null && _frozenNodes.Contains(node);

    internal bool IsFrozenGap(int gapIndex) => _frozenGaps is not null && _frozenGaps[gapIndex];

    internal bool IsFrozenToken(int tokenIndex) => _frozenTokens is not null && _frozenTokens[tokenIndex];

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
        int owner = _trailingOwners[gapIndex];
        SyntaxTriviaList oldTrailing = GetGapTrailing(gapIndex);
        SyntaxTriviaList oldLeading = _leading[gapIndex];

        if (owner >= 0 && !SameText(_trailing[owner], trailing))
        {
            _trailing[owner] = trailing;
            changed = true;
        }

        if (!SameText(_leading[gapIndex], leading))
        {
            _leading[gapIndex] = leading;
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

    /// <summary>Replaces only the trailing side of a gap.</summary>
    internal bool WriteTrailing(int gapIndex, SyntaxTriviaList trailing) =>
        WriteGap(gapIndex, trailing, _leading[gapIndex]);

    /// <summary>Replaces only the leading side of a gap.</summary>
    internal bool WriteLeading(int gapIndex, SyntaxTriviaList leading) =>
        WriteGap(gapIndex, GetGapTrailing(gapIndex), leading);

    /// <summary>Overrides a token's text, as raw-string indentation does. Frozen tokens ignore writes.</summary>
    internal bool WriteTokenText(int tokenIndex, string text)
    {
        if (IsFrozenToken(tokenIndex) || GetTokenText(tokenIndex) == text)
        {
            return false;
        }

        _undo?.Add(new UndoEntry(tokenIndex, IsToken: true, default, default, _tokenTexts[tokenIndex]));
        SetTokenText(tokenIndex, text == _tokens[tokenIndex].Text ? null : text);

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
                    ? GetTokenText(entry.Index) != (entry.TokenText ?? _tokens[entry.Index].Text)
                    : !SameText(entry.Trailing, GetGapTrailing(entry.Index))
                        || !SameText(entry.Leading, _leading[entry.Index]);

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

            if (_trailingOwners[entry.Index] is int owner and >= 0)
            {
                _trailing[owner] = entry.Trailing;
            }

            _leading[entry.Index] = entry.Leading;
            UpdateGapBreak(entry.Index);
        }

        _undo.RemoveRange(checkpoint, _undo.Count - checkpoint);
        Version++;
    }

    private void SetTokenText(int tokenIndex, string? text)
    {
        _tokenTexts[tokenIndex] = text;
        Version++;

        bool hasBreak = ContainsLineBreak(GetTokenText(tokenIndex));

        if (hasBreak != _tokenBreaks[tokenIndex])
        {
            _tokenBreaks[tokenIndex] = hasBreak;
            Update(tokenIndex * 2 + 1, hasBreak ? 1 : -1);
        }
    }

    /// <summary>Records the inline separator the gap's owner selected in Stage 1, including for cross-line gaps.</summary>
    internal void RecordSeparator(int gapIndex, bool space) =>
        _separators[gapIndex] = space ? InlineSeparatorRecord.Space : InlineSeparatorRecord.None;

    /// <summary>Returns the recorded separator width (0 or 1), or null when no owner selected one.</summary>
    internal int? GetRecordedSeparatorWidth(int gapIndex) =>
        _separators[gapIndex] switch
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

    /// <summary>Returns the index of the token that starts the line holding token <paramref name="tokenIndex"/>.</summary>
    internal int GetLineStartToken(int tokenIndex)
    {
        int index = tokenIndex;

        while (index > 0 && !_gapBreaks[index] && !_tokenBreaks[index - 1])
        {
            index--;
        }

        return index;
    }

    /// <summary>Returns the index of the token that ends the line holding token <paramref name="tokenIndex"/>.</summary>
    internal int GetLineEndToken(int tokenIndex)
    {
        int index = tokenIndex;

        while (index + 1 < _tokens.Length && !_tokenBreaks[index] && !_gapBreaks[index + 1])
        {
            index++;
        }

        return index;
    }

    /// <summary>Returns the current text of the whole tree.</summary>
    internal string GetText()
    {
        System.Text.StringBuilder builder = new();

        for (int index = 0; index < _tokens.Length; index++)
        {
            builder.Append(_leading[index].ToFullString());
            builder.Append(GetTokenText(index));
            builder.Append(_trailing[index].ToFullString());
        }

        return builder.ToString();
    }

    /// <summary>
    /// Returns one sorted, non-overlapping text change per gap or token whose final text differs from the source.
    /// </summary>
    internal List<TextChange> GetChanges()
    {
        List<TextChange> changes = [];

        for (int index = 0; index < _tokens.Length; index++)
        {
            SyntaxToken token = _tokens[index];
            int owner = _trailingOwners[index];
            SyntaxTriviaList originalTrailing = owner >= 0 ? _tokens[owner].TrailingTrivia : default;

            if (!SameText(originalTrailing, GetGapTrailing(index)) || !SameText(token.LeadingTrivia, _leading[index]))
            {
                int start = owner >= 0 ? _tokens[owner].Span.End : token.FullSpan.Start;
                string text = GetGapTrailing(index).ToFullString() + _leading[index].ToFullString();

                changes.Add(new TextChange(TextSpan.FromBounds(start, token.SpanStart), text));
            }

            if (_tokenTexts[index] is { } tokenText)
            {
                changes.Add(new TextChange(token.Span, tokenText));
            }
        }

        // The file's final trailing trivia belongs to the end-of-file token, which has none; nothing follows it.
        return changes;
    }

    /// <summary>Lists the gaps whose final text differs from the source text.</summary>
    internal IEnumerable<int> GetChangedGaps()
    {
        for (int index = 0; index < _tokens.Length; index++)
        {
            int owner = _trailingOwners[index];
            SyntaxTriviaList originalTrailing = owner >= 0 ? _tokens[owner].TrailingTrivia : default;

            if (!SameText(originalTrailing, GetGapTrailing(index))
                || !SameText(_tokens[index].LeadingTrivia, _leading[index])
            )
            {
                yield return index;
            }
        }
    }

    /// <summary>Lists the tokens whose text was overridden.</summary>
    internal IEnumerable<int> GetChangedTokens()
    {
        for (int index = 0; index < _tokens.Length; index++)
        {
            if (_tokenTexts[index] is not null)
            {
                yield return index;
            }
        }
    }

    internal static bool ContainsLineBreak(string text)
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

    private static SyntaxToken[] CollectTokens(SyntaxNode root, CancellationToken cancellationToken)
    {
        List<SyntaxToken> tokens = new(256);
        Stack<SyntaxNodeOrToken> stack = new();
        stack.Push(root);

        while (stack.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            SyntaxNodeOrToken item = stack.Pop();

            if (item.IsToken)
            {
                tokens.Add(item.AsToken());
                continue;
            }

            ChildSyntaxList children = item.AsNode()!.ChildNodesAndTokens();

            for (int index = children.Count - 1; index >= 0; index--)
            {
                stack.Push(children[index]);
            }
        }

        return [.. tokens];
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

        foreach (SyntaxTrivia trivia in _leading[gapIndex])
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

        if (hasBreak == _gapBreaks[gapIndex])
        {
            return;
        }

        _gapBreaks[gapIndex] = hasBreak;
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

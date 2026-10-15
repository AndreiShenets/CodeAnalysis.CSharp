using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp;

/// <summary>
/// Retains original identities and explicit layout-change provenance for one tree's normalization.
/// Only actual edits become events; observing a changed descendant does not itself create a dependency.
/// </summary>
internal sealed class FormattingChangeCollector
{
    private const string IdentityKind = "StructuralHonesty.Original";
    private const string PlacementKind = "StructuralHonesty.Placement";
    private const string EditKind = "StructuralHonesty.Edit";
    private const string BaselineKind = "StructuralHonesty.NormalizedBaseline";

    private readonly List<SyntaxNodeOrToken> _originals = [];
    private readonly List<(int Owner, int Component)> _events = [];
    private readonly Dictionary<int, ImmutableArray<int>> _paths = [];
    private readonly Dictionary<SyntaxNodeOrToken, int> _slots = [];
    private readonly Dictionary<int, List<int>> _widthHistory = [];
    private readonly Dictionary<int, (SyntaxNode Before, SyntaxNode After, int? WidthContext, HashSet<int>? MeasuredTokens, int? IntrinsicChange, HashSet<int> IntrinsicBoundaries)> _widthEdits = [];
    private readonly StructuralHonestyIndentationWalker _originalIndentation;
    private readonly FormattingOptions _options;
    private readonly CancellationToken _cancellationToken;

    internal FormattingChangeCollector(FormattingOptions options, CancellationToken cancellationToken)
    {
        _options = options;
        _cancellationToken = cancellationToken;
        _originalIndentation = new StructuralHonestyIndentationWalker(cancellationToken);
    }

    /// <summary>
    /// Gives nodes and tokens stable identities before rewriting; With/Replace operations preserve these annotations.
    /// For example, an arrow applied by replacing its method still resolves to the original arrow's source location.
    /// </summary>
    internal SyntaxNode Prepare(SyntaxNode root) => new IdentityRewriter(this).Visit(root)!;

    private sealed class IdentityRewriter(FormattingChangeCollector collector) : CSharpSyntaxRewriter
    {
        public override SyntaxNode? Visit(SyntaxNode? node) =>
            node is null ? null : base.Visit(node).WithAdditionalAnnotations(collector.CreateIdentity(node));

        public override SyntaxToken VisitToken(SyntaxToken token) =>
            token.WithAdditionalAnnotations(collector.CreateIdentity(token));
    }

    private SyntaxAnnotation CreateIdentity(SyntaxNodeOrToken original)
    {
        _cancellationToken.ThrowIfCancellationRequested();
        int identity = _originals.Count;
        _originals.Add(original);
        return new SyntaxAnnotation(IdentityKind, identity.ToString(CultureInfo.InvariantCulture));
    }

    internal SyntaxNodeOrToken Original(SyntaxNodeOrToken part) => _originals[Identity(part)];

    private static int Identity(SyntaxNodeOrToken part) =>
        int.Parse(part.GetAnnotations(IdentityKind).Single().Data, CultureInfo.InvariantCulture);

    /// <summary>
    /// Returns causes only when the observed multiline shape has no surviving author-provided break.
    /// A malformed child of an already-multiline list therefore cannot cause that list's independent normalization.
    /// </summary>
    /// <example>
    /// Expanding the block in F(() =&gt; { return 1; }) supplies the list's first break.
    /// In F( followed by an authored newline, the list already has its own multiline trigger instead.
    /// </example>
    internal ImmutableArray<int> MultilineCauses(SyntaxNode node, SyntaxToken first = default, SyntaxToken last = default)
    {
        first = first.RawKind == 0 ? node.GetFirstToken() : first;
        last = last.RawKind == 0 ? node.GetLastToken() : last;
        ImmutableArray<int>.Builder causes = ImmutableArray.CreateBuilder<int>();
        SyntaxToken previous = default;

        foreach (SyntaxToken token in node.DescendantTokens().Where(token => token.SpanStart >= first.SpanStart && token.Span.End <= last.Span.End))
        {
            _cancellationToken.ThrowIfCancellationRequested();
            // Literal contents cannot be introduced by this trivia-only formatter.
            if (HasLineBreak(token.Text))
            {
                return [];
            }

            if (previous.RawKind != 0 && HasBreak(previous, token))
            {
                ImmutableArray<int> placement = PlacementCauses(token);
                if (placement.IsEmpty)
                {
                    return [];
                }

                causes.AddRange(placement);
            }

            previous = token;
        }

        return causes.Distinct().ToImmutableArray();
    }

    /// <summary>Returns the event that established this token's current line-leading/attached placement, if any.</summary>
    internal ImmutableArray<int> PlacementCauses(SyntaxNodeOrToken part)
    {
        SyntaxToken token = part.IsToken ? part.AsToken() : part.AsNode()!.GetFirstToken();
        return token.GetAnnotations(PlacementKind)
            .Select(annotation => int.Parse(annotation.Data!, CultureInfo.InvariantCulture))
            .ToImmutableArray();
    }

    /// <summary>
    /// Combines alternatives of an OR trigger. An independently true alternative makes the decision independent;
    /// otherwise every newly established alternative supplies a causal edge.
    /// </summary>
    internal static ImmutableArray<int> Alternatives(params ImmutableArray<int>[] causes) =>
        causes.Any(static cause => cause.IsEmpty)
            ? []
            : causes.SelectMany(static cause => cause).Distinct().ToImmutableArray();

    /// <summary>
    /// Records one owned edit and marks only token boundaries whose attachment actually changed in this operation.
    /// Token order/text are invariant; this observes line connections, not a serialized or document-wide text diff.
    /// </summary>
    internal TNode Record<TNode>(
        TNode before,
        TNode after,
        SyntaxNode owner,
        StructuralHonestyIndentationWalker indentation,
        ImmutableArray<int> causes = default,
        SyntaxNode? widthContext = null,
        SyntaxToken widthToken = default
    ) where TNode : SyntaxNode
    {
        _cancellationToken.ThrowIfCancellationRequested();
        int change = _events.Count;
        _events.Add((Identity(owner), change));

        if (!causes.IsDefault)
        {
            foreach (int cause in causes)
            {
                Connect(change, cause);
            }
        }

        ImmutableArray<int> baselineCauses = indentation.GetChangeCauses(owner);

        HashSet<int>? measuredTokens = null;
        int? widthCause = null;
        if (widthContext is not null && widthToken.RawKind != 0)
        {
            measuredTokens = LineIdentities(widthContext, widthToken);
            widthCause = WidthCause(widthContext, widthToken);
            if (widthCause is int cause)
            {
                Connect(change, cause);
            }
        }

        // Carry the actual replacement's baseline, not a reconstructed document's context.
        // Unchanged subtrees need neither token enumeration nor retained replacement roots.
        indentation.UpdateKey(before, after);
        Dictionary<SyntaxToken, SyntaxToken> boundaries = [];
        HashSet<SyntaxToken> affectedBefore = [];
        HashSet<SyntaxToken> affectedAfter = [];
        foreach ((SyntaxToken oldToken, SyntaxToken newToken) in EditedTokens(before, after))
        {
            bool leadingChanged = !SameTrivia(oldToken.LeadingTrivia, newToken.LeadingTrivia);
            bool trailingChanged = !SameTrivia(oldToken.TrailingTrivia, newToken.TrailingTrivia);
            if (!leadingChanged && !trailingChanged)
            {
                continue;
            }

            boundaries[newToken] = oldToken;
            SyntaxToken previous = oldToken.GetPreviousToken();
            SyntaxToken next = oldToken.GetNextToken();
            affectedBefore.Add(oldToken);
            affectedAfter.Add(newToken);
            if (previous.RawKind != 0)
            {
                affectedBefore.Add(previous);
                SyntaxToken newPrevious = newToken.GetPreviousToken();
                if (newPrevious.RawKind != 0)
                {
                    affectedAfter.Add(newPrevious);
                }
            }

            if (next.RawKind != 0)
            {
                affectedBefore.Add(next);
                SyntaxToken newNext = newToken.GetNextToken();
                if (newNext.RawKind != 0)
                {
                    affectedAfter.Add(newNext);
                    if (trailingChanged)
                    {
                        boundaries[newNext] = next;
                    }
                }
            }
        }

        HashSet<SyntaxToken> placements = [];
        Dictionary<SyntaxToken, uint> baselines = [];
        HashSet<SyntaxToken> intrinsicBoundaries = [];
        bool baselineChanged = false;
        foreach (KeyValuePair<SyntaxToken, SyntaxToken> boundary in boundaries)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            SyntaxToken oldToken = boundary.Value;
            SyntaxToken newToken = boundary.Key;
            SyntaxToken oldPrevious = oldToken.GetPreviousToken();
            SyntaxToken newPrevious = newToken.GetPreviousToken();
            if (newPrevious.RawKind == 0)
            {
                newPrevious = oldPrevious;
            }

            bool oldBreak = HasBreak(oldPrevious, oldToken);
            bool newBreak = HasBreak(newPrevious, newToken);
            if (oldBreak != newBreak)
            {
                placements.Add(newToken);
            }

            if (!SameTrivia(oldPrevious.TrailingTrivia, newPrevious.TrailingTrivia)
                || !SameTrivia(oldToken.LeadingTrivia, newToken.LeadingTrivia))
            {
                uint priorBaseline =
                    oldToken.GetAnnotations(BaselineKind).SingleOrDefault() is { } normalized
                        ? uint.Parse(normalized.Data, CultureInfo.InvariantCulture)
                        : _originalIndentation.GetIndentCount(Original(oldToken));

                uint currentBaseline = indentation.GetIndentCount(newToken);
                baselines.Add(newToken, currentBaseline);
                baselineChanged |= priorBaseline != currentBaseline;
                // New boundaries required by an induced expansion are not pre-existing defects.
                // Existing boundaries can still contain independent indentation/EOL/gap repairs.
                bool intrinsicBoundary =
                    oldBreak && !newBreak
                        ? !IsAcceptedSeparatedBoundary(oldPrevious, oldToken, priorBaseline)
                        : !IsBaselineOnly(oldPrevious, oldToken, newPrevious, newToken, priorBaseline, currentBaseline);

                if ((oldBreak || (causes.IsDefaultOrEmpty && widthCause is null)) && intrinsicBoundary)
                {
                    intrinsicBoundaries.Add(newToken);
                }
            }
        }

        int? intrinsicChange = null;
        if (intrinsicBoundaries.Count > 0
            && (!causes.IsDefaultOrEmpty || widthCause is not null || (baselineChanged && !baselineCauses.IsEmpty)))
        {
            // One call may repair both an induced layout and an original defect. Keep the
            // latter owner even when the caller supplied an explicit placement/width cause.
            int intrinsic = _events.Count;
            _events.Add((Identity(owner), intrinsic));
            intrinsicChange = intrinsic;
        }

        if (baselineChanged)
        {
            foreach (int cause in baselineCauses)
            {
                Connect(change, cause);
            }
        }

        HashSet<int> affectedLines = [];
        AddAffectedLines(before.SyntaxTree.GetRoot(_cancellationToken), affectedBefore, affectedLines);
        AddAffectedLines(after, affectedAfter, affectedLines);

        SyntaxAnnotation placementAnnotation = new(PlacementKind, change.ToString(CultureInfo.InvariantCulture));
        after = after.ReplaceTokens(
            placements.Concat(baselines.Keys).Distinct(),
            (original, rewritten) =>
            {
                if (placements.Contains(original))
                {
                    SyntaxAnnotation placement =
                        intrinsicChange is int intrinsic && intrinsicBoundaries.Contains(original)
                            ? new SyntaxAnnotation(PlacementKind, intrinsic.ToString(CultureInfo.InvariantCulture))
                            : placementAnnotation;

                    rewritten = rewritten.WithoutAnnotations(PlacementKind).WithAdditionalAnnotations(placement);
                }

                return baselines.TryGetValue(original, out uint baseline)
                    ? rewritten.WithoutAnnotations(BaselineKind).WithAdditionalAnnotations(new SyntaxAnnotation(BaselineKind, baseline.ToString(CultureInfo.InvariantCulture)))
                    : rewritten;
            }
        );
        after = after.WithAdditionalAnnotations(new SyntaxAnnotation(EditKind, change.ToString(CultureInfo.InvariantCulture)));

        // Keep local actual snapshots. Only a later width consumer may need an enclosing
        // reconstruction, and only within that consumer's original measurement bounds.
        _widthEdits.Add(change, (before, after, widthContext is null ? null : Identity(widthContext), measuredTokens,
            intrinsicChange, new HashSet<int>(intrinsicBoundaries.Select(static token => Identity(token)))));

        foreach (int token in affectedLines)
        {
            if (!_widthHistory.TryGetValue(token, out List<int>? history))
            {
                history = [];
                _widthHistory.Add(token, history);
            }

            history.Add(change);
        }

        return after;
    }

    /// <summary>
    /// Visits only replaced syntax branches; unchanged descendant interiors cannot contain trivia edits.
    /// For a type with one changed header token, member tokens are skipped by shared syntax identity.
    /// </summary>
    private IEnumerable<(SyntaxToken Before, SyntaxToken After)> EditedTokens(SyntaxNodeOrToken before, SyntaxNodeOrToken after)
    {
        _cancellationToken.ThrowIfCancellationRequested();
        if (before.IsIncrementallyIdenticalTo(after))
        {
            yield break;
        }

        if (before.IsToken)
        {
            yield return (before.AsToken(), after.AsToken());
            yield break;
        }

        // Enumerators advance positions once; indexing a wide child list repeatedly would
        // rescan sibling widths even though the member interiors are unchanged.
        ChildSyntaxList.Enumerator oldChildren = before.AsNode()!.ChildNodesAndTokens().GetEnumerator();
        ChildSyntaxList.Enumerator newChildren = after.AsNode()!.ChildNodesAndTokens().GetEnumerator();
        while (oldChildren.MoveNext())
        {
            newChildren.MoveNext();
            foreach ((SyntaxToken oldToken, SyntaxToken newToken) in EditedTokens(oldChildren.Current, newChildren.Current))
            {
                yield return (oldToken, newToken);
            }
        }
    }

    private bool HasBreak(SyntaxToken previous, SyntaxToken token) =>
        previous.TrailingTrivia.Any(IsMultiline) || token.LeadingTrivia.Any(IsMultiline);

    private static bool IsMultiline(SyntaxTrivia trivia) => HasLineBreak(trivia.ToFullString());

    private static bool HasLineBreak(string text) => text.Any(static character => character is '\r' or '\n' or '\u0085' or '\u2028' or '\u2029');

    /// <summary>
    /// Enumerates token starts on the target's physical line within the selected measurement bounds.
    /// For example, a method context excludes a same-line neighboring field; a root context includes it.
    /// </summary>
    private HashSet<int> LineIdentities(SyntaxNode context, SyntaxToken target)
    {
        SyntaxToken first = context.GetFirstToken();
        SyntaxToken last = context.GetLastToken();
        SyntaxToken token = target;
        while (token != first)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            SyntaxToken previous = token.GetPreviousToken();
            if (previous.RawKind == 0 || HasLineBreak(previous.Text) || HasBreak(previous, token))
            {
                break;
            }

            token = previous;
        }

        HashSet<int> identities = [];
        while (token.RawKind != 0)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            identities.Add(Identity(token));
            if (token == last || HasLineBreak(token.Text))
            {
                break;
            }

            SyntaxToken next = token.GetNextToken();
            if (next.RawKind == 0 || HasBreak(token, next))
            {
                break;
            }

            token = next;
        }

        return identities;
    }

    /// <summary>
    /// Records histories only for physical lines touching changed trivia, including adjoining code outside the edit.
    /// For example, joining a parameter opener also affects the earlier method-name line, not unrelated members.
    /// </summary>
    private void AddAffectedLines(SyntaxNode root, HashSet<SyntaxToken> affected, HashSet<int> identities)
    {
        HashSet<int> visited = [];
        foreach (SyntaxToken token in affected)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            if (visited.Contains(Identity(token)))
            {
                continue;
            }

            visited.UnionWith(LineIdentities(root, token));
        }

        identities.UnionWith(visited);
    }

    /// <summary>
    /// Finds the actual edit introducing the measured overlength, or the latest unresolved width correction.
    /// Indenting a fitting method line past the limit supplies a cause; editing an already-overlong line does not.
    /// A fitting intervening snapshot ends the chain, measured in this decision's bounds, without formatter replay.
    /// </summary>
    private int? WidthCause(SyntaxNode context, SyntaxToken target)
    {
        int identity = Identity(target);
        if (!_widthHistory.TryGetValue(identity, out List<int>? history))
        {
            return null;
        }

        SyntaxNode root = context.SyntaxTree.GetRoot(_cancellationToken);
        for (int index = history.Count - 1; index >= 0; index--)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            int change = history[index];
            (SyntaxNode before, SyntaxNode after, int? widthContext, HashSet<int>? measuredTokens,
                int? intrinsicChange, HashSet<int> intrinsicBoundaries) = _widthEdits[change];
            // ReplaceNodes callbacks may still be visiting an earlier sibling snapshot. Only applied
            // operations can cause this decision; a matching identity alone does not prove application.
            if (!FindPart(root, Identity(before)).GetAnnotations(EditKind)
                    .Any(annotation => int.Parse(annotation.Data, CultureInfo.InvariantCulture) == change))
            {
                continue;
            }

            SyntaxNode? oldContext = FindPart(before, Identity(context)).AsNode();
            SyntaxNode? newContext = FindPart(after, Identity(context)).AsNode();
            if (oldContext is null)
            {
                // Use the edit's actual enclosing snapshot, never a newer sibling callback's
                // layout. Reconstruction is provenance-only and cannot affect formatting.
                oldContext = before.Ancestors().FirstOrDefault(ancestor => Identity(ancestor) == Identity(context));
                newContext = oldContext?.ReplaceNode(before, after);
            }

            SyntaxToken oldToken = oldContext is null ? default : FindPart(oldContext, identity).AsToken();
            SyntaxToken newToken = newContext is null ? default : FindPart(newContext, identity).AsToken();
            if (oldContext is null || newContext is null || oldToken.RawKind == 0 || newToken.RawKind == 0)
            {
                continue;
            }

            long newWidth = newContext.GetLineWidth(_options, newToken, _cancellationToken);
            if (newWidth <= _options.MaxLineLength)
            {
                return null;
            }

            long oldWidth = oldContext.GetLineWidth(_options, oldToken, _cancellationToken);
            if (oldWidth <= _options.MaxLineLength)
            {
                return intrinsicChange is int intrinsic && LineIdentities(newContext, newToken).Overlaps(intrinsicBoundaries)
                    ? intrinsic
                    : change;
            }

            if (measuredTokens?.Contains(identity) == true
                && widthContext is int measurementIdentity
                && newWidth < oldWidth
                && FindMeasurement(before, after, measurementIdentity) is { } measurement
                && FindPart(measurement, identity).AsToken() is { RawKind: not 0 } measuredToken
                && measurement.IsMaxLineLengthExceeded(_options, measuredToken, _cancellationToken))
            {
                return change;
            }
        }

        return null;
    }

    /// <summary>
    /// Restores an edit's own width bound only when continued width correction needs it.
    /// A child edit measured in its method stays method-bounded even if a later observer is outside it.
    /// </summary>
    private SyntaxNode? FindMeasurement(SyntaxNode before, SyntaxNode after, int identity) =>
        FindPart(after, identity).AsNode()
        ?? before.Ancestors().FirstOrDefault(ancestor => Identity(ancestor) == identity)?.ReplaceNode(before, after);

    /// <summary>
    /// Resolves an original identity by its unchanged child-slot path, bounded by the available snapshot root.
    /// An original method resolves inside a compilation snapshot, but not inside a detached parameter-list snapshot.
    /// Trivia-only edits preserve these paths, avoiding a document scan for each recorded operation.
    /// </summary>
    private SyntaxNodeOrToken FindPart(SyntaxNode root, int identity)
    {
        ImmutableArray<int> rootPath = OriginalPath(Identity(root));
        ImmutableArray<int> path = OriginalPath(identity);
        if (path.Length < rootPath.Length || !path.Take(rootPath.Length).SequenceEqual(rootPath))
        {
            return default;
        }

        SyntaxNodeOrToken current = root;
        for (int index = rootPath.Length; index < path.Length; index++)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            current = current.AsNode()!.ChildNodesAndTokens()[path[index]];
        }

        return current;
    }

    private ImmutableArray<int> OriginalPath(int identity)
    {
        if (!_paths.TryGetValue(identity, out ImmutableArray<int> path))
        {
            Stack<int> slots = [];
            SyntaxNodeOrToken part = _originals[identity];
            while (part.Parent is { } parent)
            {
                _cancellationToken.ThrowIfCancellationRequested();
                if (!_slots.TryGetValue(part, out int slot))
                {
                    int index = 0;
                    foreach (SyntaxNodeOrToken child in parent.ChildNodesAndTokens())
                    {
                        _cancellationToken.ThrowIfCancellationRequested();
                        _slots[child] = index++;
                    }

                    slot = _slots[part];
                }

                slots.Push(slot);
                part = parent;
            }

            path = slots.ToImmutableArray();
            _paths.Add(identity, path);
        }

        return path;
    }

    private static bool SameTrivia(SyntaxTriviaList before, SyntaxTriviaList after)
    {
        if (before.Count != after.Count)
        {
            return false;
        }

        for (int index = 0; index < before.Count; index++)
        {
            // Trivia identity/position changes on detachment; compare only this boundary's exact text.
            if (before[index].RawKind != after[index].RawKind || before[index].ToFullString() != after[index].ToFullString())
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Distinguishes an induced whitespace-only join from a repair already required before the join.
    /// One EOL and the prior baseline are accepted; zero indentation or an extra blank line is not.
    /// </summary>
    private bool IsAcceptedSeparatedBoundary(SyntaxToken previous, SyntaxToken token, uint baseline)
    {
        // Only the removed boundary's exact whitespace matters; joining must not manufacture
        // a separate correction merely because a previously accepted break disappears.
        string boundary = previous.TrailingTrivia.ToFullString() + token.LeadingTrivia.ToFullString();
        int endingLength =
            boundary.StartsWith("\r\n", StringComparison.Ordinal) ? 2 :
                boundary.Length > 0 && boundary[0] is '\r' or '\n' or '\u0085' or '\u2028' or '\u2029' ? 1 : 0;

        return endingLength > 0
            && (_options.LineEnding is null || boundary.Substring(0, endingLength) == _options.LineEnding)
            && boundary.Substring(endingLength) == _options.GetIndentation(baseline);
    }

    /// <summary>
    /// Compares one changed boundary with the pure delta between its last normalized and current structural baselines.
    /// Eight spaces becoming twelve is induced at levels two/three; zero becoming twelve also repairs an intrinsic defect.
    /// New breaks, removed gaps, EOL repairs and other changes are independent of a baseline move.
    /// </summary>
    private bool IsBaselineOnly(
        SyntaxToken oldPrevious,
        SyntaxToken oldToken,
        SyntaxToken newPrevious,
        SyntaxToken newToken,
        uint priorBaseline,
        uint currentBaseline
    )
    {
        // This boundary is the smallest exact-text region that includes trivia transferred between
        // adjacent tokens. Comparing both sides also preserves comment contents and line-ending identity.
        string before = oldPrevious.TrailingTrivia.ToFullString() + oldToken.LeadingTrivia.ToFullString();
        string after = newPrevious.TrailingTrivia.ToFullString() + newToken.LeadingTrivia.ToFullString();
        if (before == after)
        {
            return true;
        }

        long delta = ((long)currentBaseline - priorBaseline) * _options.IndentSize;
        int oldIndex = 0;
        int newIndex = 0;
        bool lineStart = oldPrevious.RawKind == 0;
        while (true)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            if (lineStart)
            {
                int oldStart = oldIndex;
                int newStart = newIndex;
                long width = 0;
                while (oldIndex < before.Length && before[oldIndex] is ' ' or '\t')
                {
                    width += before[oldIndex++] == '\t' ? _options.IndentSize : 1;
                }

                while (newIndex < after.Length && after[newIndex] is ' ' or '\t')
                {
                    newIndex++;
                }

                string oldPrefix = before.Substring(oldStart, oldIndex - oldStart);
                string newPrefix = after.Substring(newStart, newIndex - newStart);
                if (oldIndex == before.Length && newIndex == after.Length
                    && oldPrefix != _options.GetIndentation(priorBaseline))
                {
                    return false;
                }

                if (oldPrefix != newPrefix)
                {
                    long shifted = Math.Max(0, width + delta);
                    string expected =
                        _options.IndentStyle == IndentStyle.Tab
                            ? new string('\t', (int)(shifted / _options.IndentSize)) + new string(' ', (int)(shifted % _options.IndentSize))
                            : new string(' ', (int)shifted);

                    if (newPrefix != expected)
                    {
                        return false;
                    }
                }
            }

            if (oldIndex == before.Length || newIndex == after.Length)
            {
                return oldIndex == before.Length && newIndex == after.Length;
            }

            if (before[oldIndex] != after[newIndex])
            {
                return false;
            }

            lineStart = before[oldIndex++] is '\r' or '\n' or '\u0085' or '\u2028' or '\u2029';
            newIndex++;
        }
    }

    private int Component(int change)
    {
        int root = change;
        while (_events[root].Component != root)
        {
            root = _events[root].Component;
        }

        while (change != root)
        {
            int next = _events[change].Component;
            _events[change] = (_events[change].Owner, root);
            change = next;
        }

        return root;
    }

    private void Connect(int change, int cause) => _events[Component(change)] = (_events[Component(change)].Owner, Component(cause));

    /// <summary>
    /// Reports maximal changed owners within each causal component, retaining incomparable owners and original spans.
    /// An unchanged common ancestor is never a candidate, even when all of its children changed.
    /// </summary>
    internal ImmutableArray<Location> GetLocations()
    {
        HashSet<int> reported = [];
        foreach (IGrouping<int, int> group in Enumerable.Range(0, _events.Count).GroupBy(Component))
        {
            _cancellationToken.ThrowIfCancellationRequested();
            int[] owners = group.Select(change => _events[change].Owner).Distinct().ToArray();
            foreach (int owner in owners)
            {
                _cancellationToken.ThrowIfCancellationRequested();
                SyntaxNode node = _originals[owner].AsNode()!;
                if (!owners.Any(other => other != owner && node.Ancestors().Contains(_originals[other].AsNode()!)))
                {
                    reported.Add(owner);
                }
            }
        }

        return reported.Select(owner => _originals[owner].AsNode()!.GetLocation()).OrderBy(static location => location.SourceSpan.Start).ToImmutableArray();
    }
}

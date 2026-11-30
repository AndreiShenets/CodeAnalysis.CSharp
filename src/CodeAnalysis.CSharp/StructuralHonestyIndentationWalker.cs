using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp;

/// <summary>
/// Resolves structural indentation levels from syntax relationships and line-leading placement,
/// caching results by node reference or token location for a single rewrite operation.
/// </summary>
/// <remarks>
/// Use this when choosing indentation for a node or token's current layout. Results are indentation levels,
/// not whitespace widths; formatting options determine how each level is rendered.
/// When replacing a part without changing its indentation baseline, call <see cref="UpdateKey"/>
/// before resolving the replacement or its children so it retains its enclosing context.
/// </remarks>
internal sealed class StructuralHonestyIndentationWalker
{
    // Header joins are predicted without width: width reductions are their owners' later steps.
    private static readonly FormattingOptions UnboundedOptions =
        new(uint.MaxValue, FormattingOptions.DefaultIndentStyle, FormattingOptions.DefaultIndentSize, default);

    private readonly CancellationToken _cancellationToken;

    /// <summary>
    /// Keys are syntax parts (nodes or tokens), including detached replacements. Values hold each part's
    /// indentation and counterpart in the updated enclosing context. For roots, PartWithParent is the root itself.
    /// </summary>
    private readonly Dictionary<SyntaxNodeOrToken, State> _stateCache = new(SyntaxPartComparer.Instance);

    internal StructuralHonestyIndentationWalker(CancellationToken cancellationToken)
    {
        _cancellationToken = cancellationToken;
    }

    /// <summary>
    /// Associates a replacement with the original part's indentation level and its updated enclosing context.
    /// </summary>
    /// <remarks>
    /// Call after a rewrite that preserves the part's indentation baseline and before querying the
    /// replacement or its descendants. This preserves context when the replacement has no parent.
    /// Every snapshot of the part shares one entry holding its first attached snapshot and its latest one, so a
    /// sibling still attached to the pre-visit parent reads the current layout of a part visited before it; the
    /// enclosing context is rebuilt from that entry only when queried. Descendant cache entries are not copied. The
    /// caller must transfer a child's context separately when its source lies outside the replacement subtree.
    /// Do not use this to carry indentation across a move to a different structural baseline.
    /// </remarks>
    internal void UpdateKey(SyntaxNodeOrToken oldPart, SyntaxNodeOrToken newPart)
    {
        // Builds the cache entry that the replacement shares.
        _ = GetIndentCount(oldPart);

        if (oldPart == newPart)
        {
            return;
        }

        // Every snapshot of a part shares one state, so any reference to it, including a sibling of a later part,
        // reaches the latest snapshot. The enclosing context is rebuilt only when queried.
        State state = _stateCache[oldPart];
        state.Latest = newPart;
        _stateCache[newPart] = state;

        // A read-only prediction may have cached an attached argument list before its receiver broke onto a new line.
        SyntaxNode? dependentList =
            state.Original.Parent switch
            {
                InvocationExpressionSyntax invocation when invocation.Expression == state.Original
                    => invocation.ArgumentList,
                ElementAccessExpressionSyntax access when access.Expression == state.Original
                    => access.ArgumentList,
                _ => null
            };

        if (dependentList is not null && _stateCache.ContainsKey(dependentList))
        {
            InvalidateUnupdatedSubtree(dependentList);
        }
    }

    /// <summary>
    /// Records that an owner has moved the token after its first part below that part because the part will chop
    /// for width, or clears that record when <paramref name="separator"/> is null. Width queries from inside the
    /// first part then read that break as the separator, so the part measures the line the owner's move would
    /// otherwise hide from it and chops as predicted.
    /// </summary>
    /// <example>At max_line_length = 27, an assignment moves <c>=</c> below <c>flags[i + 1000000]</c> before
    /// visiting it; the list still measures <c>flags[i + 1000000] =</c> and chops:
    /// <code>
    ///         flags[
    ///             i + 1000000
    ///         ]
    ///             = i + 1
    ///                 &lt; flags.Length;
    /// </code></example>
    internal void HideFirstPartBreakForWidth(SyntaxNode owner, SyntaxTriviaList? separator)
    {
        _ = GetIndentCount(owner);

        _stateCache[owner].FirstPartWidthSeparator = separator;
    }

    private void InvalidateUnupdatedSubtree(SyntaxNode root)
    {
        foreach (SyntaxNodeOrToken descendant in root.DescendantNodesAndTokensAndSelf())
        {
            _cancellationToken.ThrowIfCancellationRequested();

            if (_stateCache.TryGetValue(descendant, out State? entry)
                && SyntaxPartComparer.Instance.Equals(entry.Original, entry.Latest)
            )
            {
                _stateCache.Remove(descendant);
            }
        }
    }

    /// <summary>Checks leading placement in the available enclosing context without changing the cache.</summary>
    /// <example><c>using System;</c> has a leading directive but an inline semicolon.</example>
    internal bool IsLeading(SyntaxNodeOrToken part) =>
        Contextualize(part, part, ContextMode.Layout).IsLeading(_cancellationToken);

    /// <summary>
    /// Tests the line containing a candidate's first token in the original node's available enclosing context.
    /// Restores registered parent context around the candidate without registering it or changing the cache.
    /// With no available parent context, measurement uses only the candidate's own text.
    /// </summary>
    /// <example>
    /// For a candidate base list inside this record, the measured line includes the exterior semicolon:
    /// <code>
    /// record R
    ///     : ILongMarkerA, ILongMarkerB;
    /// </code>
    /// The line is 33 characters: a maximum of 32 returns true; a maximum of 33 returns false.
    /// </example>
    internal bool IsMaxLineLengthExceeded(SyntaxNode original, SyntaxNode candidate, FormattingOptions options)
    {
        _cancellationToken.ThrowIfCancellationRequested();

        SyntaxNodeOrToken contextualCandidate =
            Contextualize(original, candidate, ContextMode.Width);

        return GetFirstToken(contextualCandidate).IsMaxLineLengthExceeded(options, _cancellationToken);
    }

    /// <summary>
    /// Returns a candidate replacement placed in the original node's available enclosing context, restoring
    /// registered parent context without registering the result or changing the cache. Use it for read-only
    /// queries that need the candidate's current ancestors and following code.
    /// </summary>
    /// <example>For a candidate <c>&lt;string&gt;</c> replacing the type list of <c>J&lt;string&gt;</c> in
    /// <c>J&lt;string&gt;("first", "second");</c>, returns that list whose ancestors include the invocation.</example>
    internal SyntaxNode GetInContext(SyntaxNode original, SyntaxNode candidate)
    {
        _cancellationToken.ThrowIfCancellationRequested();

        return Contextualize(original, candidate, ContextMode.Layout).AsNode()!;
    }

    /// <summary>
    /// Returns a node in its available enclosing context, restoring registered parents without registering
    /// anything, so an owner can read the syntax around it, such as the access chain it belongs to.
    /// </summary>
    /// <example>For the replaced <c>items.FilterBy</c> of <c>items.FilterBy(value).OrderBy(value)</c>, returns
    /// that access attached below the current <c>.OrderBy</c> access.</example>
    internal TNode GetInContext<TNode>(TNode node)
        where TNode : SyntaxNode =>
        (TNode)GetInContext(node, node);

    /// <summary>
    /// Tests the line containing a chosen candidate token in the original node's available enclosing context,
    /// like the first-token overload. The target must belong to the candidate; nothing is registered or cached.
    /// </summary>
    /// <example>For this candidate with target <c>(</c>, measures the <c>foreach</c> line rather than the
    /// <c>await</c> line:
    /// <code>
    /// await // keep
    ///     foreach (var item in items)
    /// </code></example>
    internal bool IsMaxLineLengthExceeded(
        SyntaxNode original,
        SyntaxNode candidate,
        SyntaxToken target,
        FormattingOptions options
    )
    {
        _cancellationToken.ThrowIfCancellationRequested();

        SyntaxNode contextualCandidate =
            Contextualize(original, candidate, ContextMode.Width).AsNode()!;

        SyntaxToken contextualTarget =
            contextualCandidate.FindToken(contextualCandidate.SpanStart + (target.SpanStart - candidate.SpanStart));

        return contextualTarget.IsMaxLineLengthExceeded(options, _cancellationToken);
    }

    /// <summary>
    /// Tests whether a candidate's token follows a narrow left part, measured in the original node's available
    /// enclosing context, so code before the candidate on its line counts. Nothing is registered or cached.
    /// </summary>
    /// <example>For the value of a detached <c>a = "text"</c> inside <c>return a = "text";</c>: false, since the
    /// line starts at <c>return</c>; the detached candidate alone would start at <c>a</c> and return true.</example>
    internal bool FollowsNarrowLeftPart(
        SyntaxNode original,
        SyntaxNode candidate,
        SyntaxToken target,
        FormattingOptions options
    )
    {
        _cancellationToken.ThrowIfCancellationRequested();

        SyntaxNode contextualCandidate =
            Contextualize(original, candidate, ContextMode.Width).AsNode()!;

        SyntaxToken contextualTarget =
            contextualCandidate.FindToken(contextualCandidate.SpanStart + (target.SpanStart - candidate.SpanStart));

        return contextualTarget.FollowsNarrowLeftPart(options, _cancellationToken);
    }

    /// <summary>
    /// Tests the full line a candidate's token range will occupy once its whitespace-only breaks join, in the
    /// original node's available enclosing context. Both targets must belong to the candidate; nothing is
    /// registered or cached. Use it only when the range's breaks will join.
    /// </summary>
    /// <example>For a candidate clause whose value will not be multiline, from <c>=</c> through <c>k</c>:
    /// <code>
    ///         bool a = o is int
    ///                       k;
    /// </code>
    /// The joined line <c>"        bool a = o is int k;"</c> is 27 columns: true at a maximum of 26.</example>
    internal bool IsJoinedMaxLineLengthExceeded(
        SyntaxNode original,
        SyntaxNode candidate,
        SyntaxToken first,
        SyntaxToken last,
        FormattingOptions options
    )
    {
        _cancellationToken.ThrowIfCancellationRequested();

        SyntaxNode contextualCandidate =
            Contextualize(original, candidate, ContextMode.Width).AsNode()!;

        SyntaxToken contextualFirst =
            contextualCandidate.FindToken(contextualCandidate.SpanStart + (first.SpanStart - candidate.SpanStart));
        SyntaxToken contextualLast =
            contextualCandidate.FindToken(contextualCandidate.SpanStart + (last.SpanStart - candidate.SpanStart));

        return contextualFirst.IsJoinedMaxLineLengthExceeded(contextualLast, options, _cancellationToken);
    }

    /// <summary>
    /// Tests whether a part starts the header of its nearest enclosing statement or member declaration, so
    /// nothing of that host precedes it. Reads only first tokens along the available enclosing context.
    /// </summary>
    /// <example>For the ref type in each declaration:
    /// <code>
    /// ref readonly int M();          // true
    /// ref int x = ref y;             // true
    /// public ref int M();            // false; public starts the method
    /// scoped ref int x = ref y;      // false; scoped starts the local
    /// foreach (ref int x in values)  // false; foreach starts the statement
    /// </code></example>
    internal bool StartsHost(SyntaxNodeOrToken part)
    {
        SyntaxNodeOrToken contextual = Contextualize(part, part, ContextMode.Layout);
        SyntaxToken first = GetFirstToken(contextual);

        for (SyntaxNode? ancestor = contextual.Parent; ancestor is not null; ancestor = ancestor.Parent)
        {
            _cancellationToken.ThrowIfCancellationRequested();

            if (GetFirstHeaderToken(ancestor) != first)
            {
                return false;
            }

            if (ancestor is StatementSyntax or MemberDeclarationSyntax)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Returns the cached part with its preserved parent, or the supplied syntax when uncached.</summary>
    /// <example>A rewritten using directive resolves to its current contents inside its preserved namespace.</example>
    private SyntaxNodeOrToken GetPartWithParent(SyntaxNodeOrToken part) =>
        _stateCache.TryGetValue(part, out State? state)
            ? ReplaceInContext(state.Original, state.Latest, ContextMode.Layout)
            : part;

    /// <summary>
    /// Places a candidate where a part stands in its enclosing context: in place of the part's first attached
    /// snapshot when the part is registered, otherwise in place of the part itself.
    /// </summary>
    /// <example>For a detached replacement of a registered argument list, returns the candidate inside the
    /// invocation as it now stands.</example>
    private SyntaxNodeOrToken Contextualize(SyntaxNodeOrToken part, SyntaxNodeOrToken candidate, ContextMode mode) =>
        ReplaceInContext(_stateCache.TryGetValue(part, out State? state) ? state.Original : part, candidate, mode);

    /// <summary>
    /// Replaces one direct child in its immediate contextual parent and retrieves the attached counterpart.
    /// Nodes and tokens use the same child ordinal; parentless parts retain their own syntax.
    /// </summary>
    /// <remarks>
    /// Always restores the available enclosing chain around the updated parent, using registered counterparts
    /// where present, so a replacement nested below other replacements still sees its ancestors, such as a
    /// return statement. Only <see cref="UpdateKey"/> registers the result; queries leave the cache unchanged.
    /// </remarks>
    /// <example>
    /// Replacing a directive in <c>namespace N { using System; }</c> with <c>using System.Text;</c>
    /// returns that new directive with the updated namespace as its parent, without mutating either input.
    /// </example>
    private SyntaxNodeOrToken ReplaceInContext(SyntaxNodeOrToken oldContext, SyntaxNodeOrToken newPart, ContextMode mode)
    {
        if (oldContext.Parent is null)
        {
            return newPart;
        }

        if (oldContext.IsNode != newPart.IsNode || newPart.RawKind == 0)
        {
            throw new ArgumentException("Expected a node or token replacement of the same category.", nameof(newPart));
        }

        // Rebuilds the enclosing chain upward with a loop, so a deep chain does not grow the call stack, then
        // descends the attached result along the recorded child ordinals.
        List<int> ordinals = [];
        SyntaxNodeOrToken context = oldContext;
        SyntaxNodeOrToken replacement = newPart;

        while (true)
        {
            SyntaxNode parent = context.Parent!;
            int ordinal = GetChildOrdinal(parent, context);

            // Siblings take their latest snapshots, so a later part sees an earlier part's current layout.
            SyntaxNode withSiblings = WithLatestSiblings(parent, ordinal, mode);
            SyntaxNodeOrToken current = withSiblings.ChildNodesAndTokens()[ordinal];

            SyntaxNode updatedParent =
                current.IsNode
                    ? withSiblings.ReplaceNode(current.AsNode()!, replacement.AsNode()!)
                    : withSiblings.ReplaceToken(current.AsToken(), replacement.AsToken());

            ordinals.Add(ordinal);

            bool hasParentState = _stateCache.TryGetValue(parent, out State? parentState);

            if (mode == ContextMode.Width
                && ordinal == 0
                && parentState?.FirstPartWidthSeparator is SyntaxTriviaList separator
            )
            {
                updatedParent = JoinFirstPartBreak(updatedParent, separator);
            }

            SyntaxNodeOrToken next = hasParentState ? parentState!.Original : parent;

            if (next.Parent is not null)
            {
                context = next;
                replacement = updatedParent;

                continue;
            }

            SyntaxNodeOrToken result = updatedParent;

            for (int level = ordinals.Count - 1; level >= 0; level--)
            {
                result = result.AsNode()!.ChildNodesAndTokens()[ordinals[level]];
            }

            return result;
        }
    }

    /// <summary>
    /// Joins a whitespace-only break after a parent's first part with the separator, for width queries from inside
    /// that part; any other trivia keeps the parent unchanged.
    /// </summary>
    /// <example>With one space, <c>flags[i + 1000000]</c> / <c>= value</c> reads as
    /// <c>flags[i + 1000000] = value</c>.</example>
    private static SyntaxNode JoinFirstPartBreak(SyntaxNode parent, SyntaxTriviaList separator)
    {
        SyntaxToken end = GetLastToken(parent.ChildNodesAndTokens()[0]);
        SyntaxToken following = end.GetNextToken();

        if (end.IsMissing
            || !parent.FullSpan.Contains(following.FullSpan)
            || !end.TrailingTrivia.All(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia) || trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            || !following.LeadingTrivia.All(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia))
        )
        {
            return parent;
        }

        return parent.ReplaceTokens(
            [end, following],
            (original, _) =>
                original == end
                    ? original.WithTrailingTrivia(separator)
                    : original.WithLeadingTrivia()
        );
    }

    /// <summary>
    /// Returns the parent with each direct child other than the one at <paramref name="skip"/> replaced by its
    /// latest registered snapshot. Width queries skip a sibling that became multiline from a single line: width
    /// reductions apply right to left, so a later part measures the line before an earlier part's reduction,
    /// while joins and placement stay visible. A chain's hop breaks stay visible too: the chain decides them
    /// before its parts, so a later part measures its hop line.
    /// </summary>
    /// <example>For the argument list of <c>items.FilterBy(other)</c>, returns the invocation whose receiver
    /// already moved <c>.FilterBy</c> to its own line. For the argument list of <c>Create&lt;int, string&gt;(1, "a")</c>,
    /// a width query keeps the type arguments compact even after they chopped.</example>
    private SyntaxNode WithLatestSiblings(SyntaxNode parent, int skip, ContextMode mode)
    {
        Dictionary<SyntaxNode, SyntaxNode>? nodes = null;
        Dictionary<SyntaxToken, SyntaxToken>? tokens = null;
        ChildSyntaxList children = parent.ChildNodesAndTokens();

        for (int index = 0; index < children.Count; index++)
        {
            _cancellationToken.ThrowIfCancellationRequested();

            SyntaxNodeOrToken child = children[index];

            if (index == skip
                || !_stateCache.TryGetValue(child, out State? state)
                || SyntaxPartComparer.Instance.Equals(state.Latest, child)
                || state.Latest.IsNode != child.IsNode
                || (
                    mode == ContextMode.Width
                    && !SpansLines(child)
                    && SpansLines(state.Latest)
                    && !BreaksChainHop(state.Latest)
                )
            )
            {
                continue;
            }

            if (child.IsNode)
            {
                (nodes ??= [])[child.AsNode()!] = state.Latest.AsNode()!;
            }
            else
            {
                (tokens ??= [])[child.AsToken()] = state.Latest.AsToken();
            }
        }

        return nodes is null && tokens is null
            ? parent
            : parent.ReplaceSyntax(
                nodes?.Keys ?? (IEnumerable<SyntaxNode>)[],
                (original, _) => nodes![original],
                tokens?.Keys ?? (IEnumerable<SyntaxToken>)[],
                (original, _) => tokens![original],
                [],
                static (original, _) => original
            );
    }

    /// <summary>
    /// Tests whether a part breaks an access chain: a member-access or conditional-access operator in it, or a
    /// <c>!</c> before one, leads its line.
    /// </summary>
    /// <example><c>items.Where(x)</c> / <c>.Select(x)</c> and <c>items</c> / <c>!.Count</c>: true.
    /// <c>Create&lt;</c> / <c>int</c> / <c>&gt;</c>: false.</example>
    private bool BreaksChainHop(SyntaxNodeOrToken part)
    {
        if (part.AsNode() is not { } node || node.SyntaxTree is not { } tree)
        {
            return false;
        }

        foreach (SyntaxToken token in node.DescendantTokens())
        {
            _cancellationToken.ThrowIfCancellationRequested();

            // A '!' before a hop's operator leads the hop line, as in items / !.Count.
            bool leadsHop =
                (
                    token.Parent is MemberAccessExpressionSyntax or ConditionalAccessExpressionSyntax or MemberBindingExpressionSyntax
                    && token.Kind() is SyntaxKind.DotToken or SyntaxKind.QuestionToken or SyntaxKind.MinusGreaterThanToken
                )
                || (
                    token.IsKind(SyntaxKind.ExclamationToken)
                    && token.Parent is PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } bang
                    && bang.Parent is MemberAccessExpressionSyntax or ConditionalAccessExpressionSyntax
                );

            if (leadsHop
                && token.GetPreviousToken() is { RawKind: not 0 } previous
                && !previous.Span.ConnectsOnTheSameLineWith(token.Span, tree, _cancellationToken)
            )
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Tests whether a part's own span covers more than one line.</summary>
    /// <example><c>&lt;int, string&gt;</c>: false; the same list chopped one entry per line: true.</example>
    private bool SpansLines(SyntaxNodeOrToken part) =>
        part.SyntaxTree is { } tree && part.Span.IsMultiline(tree, _cancellationToken);

    /// <summary>Returns the position of a direct child among its parent's nodes and tokens.</summary>
    /// <example>For <c>(</c> in <c>M()</c>'s argument list: 0.</example>
    private int GetChildOrdinal(SyntaxNode parent, SyntaxNodeOrToken child)
    {
        ChildSyntaxList children = parent.ChildNodesAndTokens();

        for (int index = 0; index < children.Count; index++)
        {
            _cancellationToken.ThrowIfCancellationRequested();

            if (children[index] == child)
            {
                return index;
            }
        }

        throw new InvalidOperationException("The contextual part is not a direct child of its parent.");
    }

    /// <summary>
    /// Returns a node or token's structural indentation level, resolving source-and-offset
    /// relationships up to a cached part or the root and caching the resulting levels.
    /// </summary>
    /// <remarks>
    /// Use before formatting a part's indentation, once its line placement is established.
    /// The result depends on syntax relationships and which tokens are line-leading, not on the
    /// number of spaces or tabs currently present. Supply a part with its enclosing context intact,
    /// or preserve that context with <see cref="UpdateKey"/> when replacing an ancestor.
    /// An uncached parentless part or a default part starts at level zero.
    /// </remarks>
    /// <returns>The number of indentation levels to render using the formatting options.</returns>
    internal uint GetIndentCount(SyntaxNodeOrToken part)
    {
        _cancellationToken.ThrowIfCancellationRequested();

        if (_stateCache.TryGetValue(part, out State? state))
        {
            return state.IndentCount;
        }

        Stack<(SyntaxNodeOrToken Part, uint Offset)> unresolvedPath = new();
        SyntaxNodeOrToken current = part;

        while (current.RawKind != 0 && !_stateCache.TryGetValue(current, out state))
        {
            _cancellationToken.ThrowIfCancellationRequested();

            (SyntaxNodeOrToken source, uint offset) = GetIndentationRelation(current);

            unresolvedPath.Push((current, offset));
            current = source;
        }

        uint indent = current.RawKind == 0 ? 0u : state.IndentCount;

        while (unresolvedPath.Count > 0)
        {
            _cancellationToken.ThrowIfCancellationRequested();

            (SyntaxNodeOrToken resolved, uint offset) = unresolvedPath.Pop();

            indent += offset;
            _stateCache[resolved] = new(indent, resolved, resolved);
        }

        return indent;
    }

    /// <summary>
    /// Returns the indentation of standalone leading trivia without changing the code's baseline.
    /// </summary>
    internal uint GetLeadingTriviaIndentCount(SyntaxNodeOrToken part)
    {
        uint indentCount = GetIndentCount(part);

        // Leading comments stay inside these delimiters; the closing tokens retain their own baseline.
        return part.Kind() switch
        {
            SyntaxKind.CloseBraceToken or SyntaxKind.CloseParenToken => indentCount + 1,
            _ => indentCount
        };
    }

    /// <summary>
    /// Identifies the node or token whose expected level supplies this part's baseline and the
    /// whole-level offset to add. A default source denotes the root's zero baseline.
    /// Attached argument lists inherit the preceding direct component's start, including a continued creation type.
    /// Argument-list closers return to that baseline and standalone commas use one additional level.
    /// Type-parameter entries and commas use one level beyond the list start even when inline;
    /// the closing angle bracket returns to the list baseline without observing entry interiors.
    /// A type-argument list starts at the level of the code leading its generic name's line, one level in
    /// when protective trivia keeps its opener on its own line; entries and commas add one level and the
    /// closer returns to the list baseline.
    /// A qualified or alias-qualified name's separator and following part use the level of the code leading
    /// the name's first line, one level in when they start their own line.
    /// Clause direct continuations use one flat level beyond where; inline clauses inherit the
    /// preceding direct header component's start, not a closing line inside that component.
    /// Attribute lists inherit the host start; entries and commas use B + 1, or B + 2 when
    /// the target starts below the opener. Closers return to B, never a preceding entry's level.
    /// A base list and its colon share a start. A leading list uses one level beyond the declaration name;
    /// an inline list inherits the preceding direct header component's start.
    /// Separated base entries and commas use one level beyond the declaration name;
    /// inline entries inherit their preceding colon or entry's structural start.
    /// A primary-base argument opener inherits the entry type's start when attached,
    /// or its ordinary continuation level when detached, never the type's last-token level.
    /// Collection-expression closers return to the collection baseline; entries and commas use one more level.
    /// Property, positional, list and parenthesized pattern closers return to their pattern baseline. A pattern
    /// joined to a leading is continues the is line; binary-pattern operators use the unit's operator level.
    /// Initializer children inherit the initializer baseline. A separated child adds one level
    /// after an inline colon, but no extra level after a leading colon.
    /// Variable declarations and scoped/ref types inherit their immediate parent's baseline;
    /// ref-type internal keywords and the underlying type use one flat continuation beyond it.
    /// Placement before ref remains with the enclosing owner. A for declaration or foreach iteration type starting
    /// its own line is a header section one level beyond the statement; later separated initializer/incrementor
    /// entries use two levels, a guarded foreach name continues its type one level in, and a foreach expression
    /// inline after a line-leading in continues the in line.
    /// An inline declarator continues a declaration separated from its host's start one level beyond
    /// that host, so a split value adds a level to the declaration line; leading declarators stay flat.
    /// A separated for, using or fixed header declaration already has that level, so its declarators add none.
    /// An explicit-interface following token uses the specifier's baseline + 1 when separated, or inherits
    /// its terminal dot's baseline when inline. Inline operator tails inherit the preceding component.
    /// Explicit-method parameter lists, including protected detached openers, follow the preceding name
    /// component; constraint sections follow the actual method identifier rather than its qualifier.
    /// An inline indexer 'this' inherits its type or explicit terminal dot's structural start, including after a multiline type.
    /// An attached bracket list inherits 'this'; a detached opener uses the header continuation.
    /// Bracket-list commas and separated entries use the interior level, while its closer returns to the opener level.
    /// </summary>
    /// <example>
    /// In this level-1 member, the attached list and angle brackets resolve to level 2;
    /// T, U, and the comma resolve to level 3 regardless of their authored whitespace:
    /// <code>
    /// void
    ///     M&lt;T,
    ///         U
    ///     &gt;() { }
    /// </code>
    /// </example>
    /// <example>
    /// Here the creation type starts at level 2; its attached list and closer use level 2,
    /// and the separated argument uses level 3 despite the type's closing line:
    /// <code><![CDATA[
    /// class C
    /// {
    ///     object value = new
    ///         System.Tuple<
    /// int>(
    /// 1
    /// );
    /// }
    /// ]]></code>
    /// </example>
    /// <example>
    /// Here the clause starts at level 3 because the declaration name continues at level 2;
    /// its separated name, colon, constraints, and comma all use level 4 without accumulating breaks:
    /// <code><![CDATA[
    /// class C
    /// {
    ///     void
    ///         M<T>()
    ///             where
    ///                 T
    ///                 : class
    ///                 ,
    ///                 new() { }
    /// }
    /// ]]></code>
    /// </example>
    /// <example>
    /// In this level-1 member, the detached target uses level 2, attributes and commas use
    /// level 3, and the closer and first header token return to level 1:
    /// <code><![CDATA[
    /// class C
    /// {
    ///     [
    ///         return:
    ///             System.Diagnostics.CodeAnalysis.MaybeNull
    ///     ]
    ///     string M() => "";
    /// }
    /// ]]></code>
    /// </example>
    /// <example>
    /// Here the nested declaration starts at level 1 and its name at level 2; its leading colon,
    /// both entries and standalone comma resolve to level 3 without accumulating further breaks:
    /// <code><![CDATA[
    /// class Outer
    /// {
    ///     interface
    ///         I
    ///             : System.IDisposable
    ///             ,
    ///             System.ICloneable { }
    /// }
    /// ]]></code>
    /// </example>
    /// <example>
    /// Here the primary-parameter component starts at level 2, so its following inline colon
    /// and first base entry use level 2 even though the closing parenthesis is on another line:
    /// <code><![CDATA[
    /// class Outer
    /// {
    ///     class
    ///         C(
    /// int value
    /// ) : object
    ///     { }
    /// }
    /// ]]></code>
    /// </example>
    /// <example>
    /// In this level-0 declaration, the base entry type starts at level 1. Its attached argument
    /// opener and closer use level 1 despite the multiline type; the argument uses level 2.
    /// Separating the opener below a protective comment instead gives it level 2 and its argument level 3:
    /// <code><![CDATA[
    /// class B<T>(int value) { }
    /// class C(int value)
    ///     : B<
    /// int
    /// >(
    /// value
    /// )
    /// { }
    /// ]]></code>
    /// </example>
    /// <example>
    /// In this level-1 indexer, the continued name and attached list/closer use level 2; the entry uses level 3:
    /// <code>
    /// class C
    /// {
    ///     public int
    ///         this[
    ///             int i
    ///         ] =&gt; i;
    /// }
    /// </code></example>
    /// <example>
    /// Here the specifier starts at level 2. Its separated terminal dot and following identifier independently
    /// use level 3; the attached empty parameter list inherits the identifier's level without another offset:
    /// <code>
    /// class C : System.IDisposable
    /// {
    ///     void
    ///         System.IDisposable
    ///             .
    ///             Dispose()
    ///     { }
    /// }
    /// </code></example>
    private (SyntaxNodeOrToken Source, uint Offset) GetStructuralRelation(SyntaxNodeOrToken part)
    {
        SyntaxNode? parent = part.Parent;

        if (parent is null)
        {
            return (default(SyntaxNodeOrToken), 0);
        }

        // Resolve a shared beginning through the parent, never back through its own first token.
        if (GetFirstToken(part) == GetFirstHeaderToken(parent))
        {
            return (parent, 0);
        }

        bool isFirstCodeOnLine = IsFirstCodeOnLine(part);

        return (part.Kind(), parent) switch
        {
            // An expanded for, using or fixed header places its declaration one level beyond the statement.
            (SyntaxKind.VariableDeclaration, ForStatementSyntax or UsingStatementSyntax or FixedStatementSyntax)
                when isFirstCodeOnLine
                => (parent, 1),

            // A separated foreach iteration type is a header section one level beyond the statement.
            (SyntaxKind.RefType or SyntaxKind.ScopedType, CommonForEachStatementSyntax)
                when isFirstCodeOnLine
                => (parent, 1),

            (SyntaxKind.VariableDeclaration or SyntaxKind.ScopedType or SyntaxKind.RefType, _)
                => (parent, 0),

            // A header-section declaration already sits one level beyond its statement.
            // A spaced declaration is detached; its registered counterpart keeps the host.
            (SyntaxKind.VariableDeclarator, VariableDeclarationSyntax declaration)
                when !isFirstCodeOnLine
                    && GetPartWithParent(declaration).AsNode() is VariableDeclarationSyntax { Parent: { } host } contextual
                    && host is not (ForStatementSyntax or UsingStatementSyntax or FixedStatementSyntax)
                    && GetFirstToken(contextual) != GetFirstHeaderToken(host)
                    && IsFirstCodeOnLine(contextual)
                => (parent, 1),

            (_, RefTypeSyntax)
                => (parent, 1),

            (
                SyntaxKind.IdentifierToken or SyntaxKind.ThisKeyword or SyntaxKind.OperatorKeyword,
                MethodDeclarationSyntax
                or PropertyDeclarationSyntax
                or IndexerDeclarationSyntax
                or EventDeclarationSyntax
                or OperatorDeclarationSyntax
                or ConversionOperatorDeclarationSyntax
            )
                when GetPrecedingDirectComponent(parent, part).AsNode() is ExplicitInterfaceSpecifierSyntax specifier
                => isFirstCodeOnLine
                    ? (specifier, 1u)
                    : (specifier.DotToken, 0u),

            (_, OperatorDeclarationSyntax { ExplicitInterfaceSpecifier: not null } declaration)
                when !isFirstCodeOnLine
                    && (part == declaration.CheckedKeyword || part == declaration.OperatorToken)
                => (GetPrecedingDirectComponent(parent, part), 0),

            (_, ConversionOperatorDeclarationSyntax { ExplicitInterfaceSpecifier: not null } declaration)
                when !isFirstCodeOnLine
                    && (part == declaration.CheckedKeyword || part == declaration.Type)
                => (GetPrecedingDirectComponent(parent, part), 0),

            (SyntaxKind.ThisKeyword, IndexerDeclarationSyntax indexer)
                => isFirstCodeOnLine
                    ? (parent, 1u)
                    : (indexer.Type, 0u),

            (SyntaxKind.BracketedParameterList, IndexerDeclarationSyntax indexer)
                => isFirstCodeOnLine
                    ? (parent, 1u)
                    : (indexer.ThisKeyword, 0u),

            (
                SyntaxKind.OpenBraceToken or SyntaxKind.CloseBraceToken or SyntaxKind.SemicolonToken,
                RecordDeclarationSyntax
            )
                => (parent, 0),

            (SyntaxKind.OpenBraceToken or SyntaxKind.CloseBraceToken or SyntaxKind.SemicolonToken, NamespaceDeclarationSyntax)
                => (parent, 0),

            (SyntaxKind.SemicolonToken, FileScopedNamespaceDeclarationSyntax)
                => (parent, 0),

            (_, BaseNamespaceDeclarationSyntax declaration) when part == declaration.Name
                => (parent, isFirstCodeOnLine ? 1u : 0u),

            (_, NamespaceDeclarationSyntax)
                => (parent, 1),

            (_, FileScopedNamespaceDeclarationSyntax)
                => (parent, 0),

            // Direct statement starts have a structural level even before the block moves them.
            // In particular a nested block is a statement here, not a host's body at offset zero.
            // A cached replacement body is parentless but retains this relationship.
            (_, BlockSyntax)
                when part.IsNode && part.AsNode() is StatementSyntax
                => (parent, 1),

            (SyntaxKind.ParameterList, MethodDeclarationSyntax { ExplicitInterfaceSpecifier: not null })
                => (GetPrecedingDirectComponent(parent, part), 0),

            // An inline argument list continues the line where its callee ends, which may be a chain hop line.
            (SyntaxKind.ArgumentList, InvocationExpressionSyntax invocation)
                when !isFirstCodeOnLine
                => (GetLineLeadingToken(GetLastToken(GetPartWithParent(invocation.Expression))), 0),

            (SyntaxKind.ParameterList or SyntaxKind.TypeParameterList or SyntaxKind.ArgumentList, _)
                when !isFirstCodeOnLine
                => (GetPrecedingDirectComponent(parent, part), 0),

            // An element-access list continues the line where its receiver ends; a protected opener on its own
            // line adds one level.
            (SyntaxKind.BracketedArgumentList, ElementAccessExpressionSyntax access)
                => (GetLineLeadingToken(GetLastToken(GetPartWithParent(access.Expression))), isFirstCodeOnLine ? 1u : 0u),

            // A hop leads its line one level beyond the chain's start.
            (SyntaxKind.DotToken or SyntaxKind.MinusGreaterThanToken, MemberAccessExpressionSyntax)
                when isFirstCodeOnLine
                => (((ExpressionSyntax)parent).GetAccessChainRoot(), 1),

            (SyntaxKind.ExclamationToken, PostfixUnaryExpressionSyntax bang)
                when isFirstCodeOnLine
                    && bang.Parent is MemberAccessExpressionSyntax access
                    && access.Expression == bang
                => (bang.GetAccessChainRoot(), 1),

            // A ?. hop leads its line one level beyond the chain's start; a protected ?[ continues the receiver.
            (SyntaxKind.QuestionToken, ConditionalAccessExpressionSyntax access)
                when isFirstCodeOnLine
                => access.GetConditionalBinding() is MemberBindingExpressionSyntax
                    ? (access.GetAccessChainRoot(), 1u)
                    : (GetLineLeadingToken(access.Expression.GetLastToken()), 1u),

            // A binding or name kept below its protected ? or dot stays at that operator line's level.
            (_, ConditionalAccessExpressionSyntax access)
                when isFirstCodeOnLine && part == access.WhenNotNull
                => (GetLineLeadingToken(access.OperatorToken), 0),

            (_, MemberAccessExpressionSyntax access)
                when isFirstCodeOnLine && part == access.Name
                => (GetLineLeadingToken(access.OperatorToken), 0),

            (_, MemberBindingExpressionSyntax binding)
                when isFirstCodeOnLine && part == binding.Name
                => (GetLineLeadingToken(binding.OperatorToken), 0),

            (
                SyntaxKind.BaseConstructorInitializer or SyntaxKind.ThisConstructorInitializer,
                ConstructorDeclarationSyntax
            )
                => isFirstCodeOnLine
                    ? (parent, 1u)
                    : (GetPrecedingDirectComponent(parent, part), 0u),

            (_, ConstructorInitializerSyntax initializer)
                => (parent, isFirstCodeOnLine && !IsLeading(initializer) ? 1u : 0u),

            (SyntaxKind.BaseList, BaseTypeDeclarationSyntax declaration)
                => isFirstCodeOnLine
                    ? (declaration.Identifier, 1u)
                    : (GetPrecedingDirectComponent(parent, part), 0u),

            // Separated entries and commas continue one level past the colon's line.
            (_, BaseListSyntax { Parent: BaseTypeDeclarationSyntax } list)
                => isFirstCodeOnLine
                    ? (list, 1u)
                    : (GetPrecedingDirectComponent(parent, part), 0u),

            // A protected invocation opener on its own line continues the line where the callee ends.
            (SyntaxKind.ArgumentList, InvocationExpressionSyntax invocation)
                when isFirstCodeOnLine
                => (
                    GetLineLeadingToken(
                        GetLastToken(
                            ((InvocationExpressionSyntax)Contextualize(invocation, invocation, ContextMode.Layout).AsNode()!)
                                .Expression
                        )
                    ),
                    1
                ),

            // A protected creation opener on its own line continues the line where the preceding header part ends.
            (SyntaxKind.ArgumentList, BaseObjectCreationExpressionSyntax)
                when isFirstCodeOnLine
                => (GetLineLeadingToken(GetFirstToken(part).GetPreviousToken()), 1),

            // After a line-leading with keyword, the initializer shares the with line's baseline.
            (_, WithExpressionSyntax with)
                when part.IsNode
                    && part.AsNode() is InitializerExpressionSyntax
                    && GetLineLeadingToken(with.WithKeyword) == with.WithKeyword
                => (with.WithKeyword, 0),

            // A body initializer shares its creation or with expression's baseline.
            (
                _,
                BaseObjectCreationExpressionSyntax
                or WithExpressionSyntax
                or ArrayCreationExpressionSyntax
                or ImplicitArrayCreationExpressionSyntax
                or StackAllocArrayCreationExpressionSyntax
                or ImplicitStackAllocArrayCreationExpressionSyntax
            )
                when part.IsNode && part.AsNode() is InitializerExpressionSyntax
                => (parent, 0),

            (SyntaxKind.CloseBraceToken, InitializerExpressionSyntax) => (parent, 0),

            (SyntaxKind.CloseBracketToken, CollectionExpressionSyntax) => (parent, 0),

            // A separated implicit rank ']' returns to the creation's baseline.
            (
                SyntaxKind.CloseBracketToken,
                ImplicitArrayCreationExpressionSyntax or ImplicitStackAllocArrayCreationExpressionSyntax
            )
                => (parent, 0),

            (SyntaxKind.CloseParenToken, TupleExpressionSyntax or ParenthesizedVariableDesignationSyntax)
                => (parent, 0),

            // Separated pattern closers return to the pattern's baseline.
            (SyntaxKind.CloseBraceToken, PropertyPatternClauseSyntax) => (parent, 0),

            (SyntaxKind.CloseParenToken, PositionalPatternClauseSyntax or ParenthesizedPatternSyntax) => (parent, 0),

            (SyntaxKind.CloseBracketToken, ListPatternSyntax) => (parent, 0),

            (SyntaxKind.OpenBraceToken or SyntaxKind.CloseBraceToken, AnonymousObjectCreationExpressionSyntax)
                => (parent, 0),

            // A line-leading with keyword continues one level in, whatever its receiver.
            (SyntaxKind.WithKeyword, WithExpressionSyntax)
                => (parent, isFirstCodeOnLine ? 1u : 0u),

            (SyntaxKind.CloseParenToken, ArgumentListSyntax or AttributeArgumentListSyntax) => (parent, 0),

            // A separated ')' closes multiline parentheses at their baseline.
            (SyntaxKind.CloseParenToken, ParenthesizedExpressionSyntax) => (parent, 0),

            // A separated ')' closes multiline keyword-operand parentheses at their baseline.
            (
                SyntaxKind.CloseParenToken,
#pragma warning disable RSEXPERIMENTAL006 // UnsafeExpressionSyntax is a preview Roslyn API.
                UnsafeExpressionSyntax
#pragma warning restore RSEXPERIMENTAL006
                or CheckedExpressionSyntax
                or SizeOfExpressionSyntax
                or TypeOfExpressionSyntax
                or DefaultExpressionSyntax
                or MakeRefExpressionSyntax
                or RefTypeExpressionSyntax
                or RefValueExpressionSyntax
            )
                => (parent, 0),

            // An interpolation uses its string's baseline, whatever literal text precedes it on its line;
            // a separated '}' closes it there. In a multiline raw string the baseline is the content level, one
            // level in when the string follows code on its line, as its closing quotes are.
            (SyntaxKind.Interpolation, InterpolatedStringExpressionSyntax raw)
                when raw.StringStartToken.IsKind(SyntaxKind.InterpolatedMultiLineRawStringStartToken)
                => (parent, IsLeading(parent) ? 0u : 1u),

            (SyntaxKind.Interpolation, InterpolatedStringExpressionSyntax) => (parent, 0),

            (SyntaxKind.CloseBraceToken, InterpolationSyntax) => (parent, 0),

            (SyntaxKind.CommaToken, ArgumentListSyntax) => (parent, 1),

            (SyntaxKind.CloseBracketToken, BracketedArgumentListSyntax) => (parent, 0),

            (SyntaxKind.CommaToken, BracketedArgumentListSyntax) => (parent, 1),

            (SyntaxKind.CloseParenToken, ParameterListSyntax) => (parent, 0),

            (SyntaxKind.CommaToken, ParameterListSyntax) => (parent, 1),

            (SyntaxKind.CloseBracketToken, BracketedParameterListSyntax) => (parent, 0),

            (SyntaxKind.CommaToken, BracketedParameterListSyntax) => (parent, 1),

            (SyntaxKind.GreaterThanToken, TypeParameterListSyntax) => (parent, 0),

            (SyntaxKind.TypeParameter or SyntaxKind.CommaToken, TypeParameterListSyntax)
                => (parent, 1),

            // A separated alias target continues one level beyond the alias start, or two levels when the alias's
            // equals leads its own line below the name. The alias may already be visited, so read its current layout.
            (_, UsingDirectiveSyntax { Alias: { } alias } directive)
                when isFirstCodeOnLine && part == directive.NamespaceOrType
                => (
                    alias,
                    GetPartWithParent(alias).AsNode() is NameEqualsSyntax current
                    && IsFirstCodeOnLine(current.EqualsToken)
                        ? 2u
                        : 1u
                ),

            // A type-argument list starts at the level of the code leading its name's line, one level in when
            // protective trivia keeps the opener on its own line; a whitespace-only break before it joins.
            (SyntaxKind.TypeArgumentList, GenericNameSyntax name)
                => (
                    GetNameLineLeadingToken(name),
                    isFirstCodeOnLine
                    && ((SyntaxNodeOrToken)name.Identifier).StaysSeparatedFrom(name.TypeArgumentList, _cancellationToken)
                        ? 1u
                        : 0u
                ),

            // A qualified name's separator and following part continue the level of the code leading the line
            // where the name starts, one level in when protective trivia keeps them on their own line. Nested
            // names share that line, so their separated parts share one level.
            (SyntaxKind.DotToken, QualifiedNameSyntax qualified)
                => (GetLineLeadingToken(qualified.GetFirstToken()), isFirstCodeOnLine ? 1u : 0u),

            (_, QualifiedNameSyntax qualified) when part == qualified.Right
                => (GetLineLeadingToken(qualified.GetFirstToken()), isFirstCodeOnLine ? 1u : 0u),

            (SyntaxKind.ColonColonToken, AliasQualifiedNameSyntax aliased)
                => (GetLineLeadingToken(aliased.GetFirstToken()), isFirstCodeOnLine ? 1u : 0u),

            (_, AliasQualifiedNameSyntax aliased) when part == aliased.Name
                => (GetLineLeadingToken(aliased.GetFirstToken()), isFirstCodeOnLine ? 1u : 0u),

            // Type-argument entries and commas use one level beyond the list; the closer returns to it.
            (SyntaxKind.GreaterThanToken, TypeArgumentListSyntax) => (parent, 0),

            (_, TypeArgumentListSyntax)
                when part.IsNode || part.IsKind(SyntaxKind.CommaToken)
                => (parent, 1),

            // Tuple-type elements and commas use one level beyond the code leading the opener's line; the closer
            // returns to that level.
            (SyntaxKind.CloseParenToken, TupleTypeSyntax tuple)
                => (GetLineLeadingToken(GetFirstToken(Contextualize(tuple, tuple, ContextMode.Layout))), 0),

            (_, TupleTypeSyntax tuple)
                when part.IsNode || part.IsKind(SyntaxKind.CommaToken)
                => (GetLineLeadingToken(GetFirstToken(Contextualize(tuple, tuple, ContextMode.Layout))), 1),

            // Function-pointer signature entries and commas use one level beyond the code leading the opener's
            // line; the closer returns to that level.
            (SyntaxKind.GreaterThanToken, FunctionPointerParameterListSyntax list)
                => (GetLineLeadingToken(GetFirstToken(Contextualize(list, list, ContextMode.Layout))), 0),

            (_, FunctionPointerParameterListSyntax list)
                when part.IsNode || part.IsKind(SyntaxKind.CommaToken)
                => (GetLineLeadingToken(GetFirstToken(Contextualize(list, list, ContextMode.Layout))), 1),

            // Unmanaged calling conventions and commas use one level beyond the code leading the opener's line;
            // the closer returns to that level.
            (SyntaxKind.CloseBracketToken, FunctionPointerUnmanagedCallingConventionListSyntax list)
                => (GetLineLeadingToken(GetFirstToken(Contextualize(list, list, ContextMode.Layout))), 0),

            (_, FunctionPointerUnmanagedCallingConventionListSyntax list)
                when part.IsNode || part.IsKind(SyntaxKind.CommaToken)
                => (GetLineLeadingToken(GetFirstToken(Contextualize(list, list, ContextMode.Layout))), 1),

            // Rank sizes and commas use one level beyond the rank; the closer returns to it.
            (SyntaxKind.CloseBracketToken, ArrayRankSpecifierSyntax) => (parent, 0),

            (_, ArrayRankSpecifierSyntax)
                when part.IsNode || part.IsKind(SyntaxKind.CommaToken)
                => (parent, 1),

            // Constraints and their commas continue one level past the colon's prefix level.
            (SyntaxKind.CommaToken, TypeParameterConstraintClauseSyntax)
                => (parent, 2),

            (_, TypeParameterConstraintClauseSyntax)
                when part.IsNode && part.AsNode() is TypeParameterConstraintSyntax
                => (parent, 2),

            (_, TypeParameterConstraintClauseSyntax) => (parent, 1),

            // Constraint interiors continue one level past the code leading the line their boundary starts on;
            // a separated struct aligns with ref, and a constructor closer returns to its opener's line.
            (SyntaxKind.QuestionToken, ClassOrStructConstraintSyntax)
                => (GetLineLeadingToken(GetFirstToken(GetPartWithParent(parent))), 1),

            (SyntaxKind.OpenParenToken, ConstructorConstraintSyntax)
                => (GetLineLeadingToken(GetFirstToken(GetPartWithParent(parent))), 1),

            (SyntaxKind.CloseParenToken, ConstructorConstraintSyntax)
                when GetPartWithParent(parent).AsNode() is ConstructorConstraintSyntax constraint
                => (GetLineLeadingToken(constraint.OpenParenToken), 0),

            (_, AllowsConstraintClauseSyntax)
                when part.IsNode || part.IsKind(SyntaxKind.CommaToken)
                => (GetLineLeadingToken(GetFirstToken(GetPartWithParent(parent))), 1),

            (SyntaxKind.StructKeyword, RefStructConstraintSyntax) => (parent, 0),

            (SyntaxKind.CloseBracketToken, AttributeListSyntax) => (parent, 0),

            (SyntaxKind.AttributeTargetSpecifier, AttributeListSyntax)
                => (parent, isFirstCodeOnLine ? 1u : 0u),

            (SyntaxKind.Attribute or SyntaxKind.CommaToken, AttributeListSyntax list)
                => (
                    parent,
                    list.Target is not null
                    && !list.OpenBracketToken.Span.ConnectsOnTheSameLineWith(
                        list.Target.Identifier.Span,
                        list.SyntaxTree,
                        _cancellationToken
                    )
                        ? 2u
                        : 1u
                ),

            (SyntaxKind.OpenBraceToken or SyntaxKind.CloseBraceToken, BlockSyntax) => (parent, 0),

            (
                SyntaxKind.SemicolonToken,
                MethodDeclarationSyntax
                or ConstructorDeclarationSyntax
                or DestructorDeclarationSyntax
                or OperatorDeclarationSyntax
                or ConversionOperatorDeclarationSyntax
                or ExpressionStatementSyntax
            )
                => (parent, 0),

            // A block below a leading lambda arrow shares the arrow's level.
            (SyntaxKind.Block, LambdaExpressionSyntax lambda)
                when IsFirstCodeOnLine(lambda.ArrowToken)
                => (lambda.ArrowToken, 0),

            // A block in a switch section is an ordinary section statement, not an attached body.
            (SyntaxKind.Block, SwitchSectionSyntax)
                => (parent, 1),

            (
                SyntaxKind.Block
                or SyntaxKind.AccessorList
                or SyntaxKind.AttributeList
                or SyntaxKind.FileScopedNamespaceDeclaration
                or SyntaxKind.GlobalStatement,
                _
            )
                => (parent, 0),

            // Separated catch and finally clauses continue the try statement at its baseline.
            (SyntaxKind.CatchClause or SyntaxKind.FinallyClause, TryStatementSyntax)
                => (parent, 0),

            // A separated catch-declaration ')' stays at the declaration baseline.
            (SyntaxKind.CloseParenToken, CatchDeclarationSyntax)
                => (parent, 0),

            // A catch name separated from its type by protective trivia continues the type.
            (SyntaxKind.IdentifierToken, CatchDeclarationSyntax declaration)
                when isFirstCodeOnLine
                => (declaration.Type, 1),

            // Unguarded catch-filter parentheses stay at the filter baseline.
            (SyntaxKind.OpenParenToken or SyntaxKind.CloseParenToken, CatchFilterClauseSyntax)
                => (parent, 0),

            // A separated else and unguarded if parentheses stay at the if baseline.
            (SyntaxKind.ElseClause or SyntaxKind.OpenParenToken or SyntaxKind.CloseParenToken, IfStatementSyntax)
                => (parent, 0),

            // Unguarded while parentheses stay at the while baseline.
            (SyntaxKind.OpenParenToken or SyntaxKind.CloseParenToken, WhileStatementSyntax)
                => (parent, 0),

            // The trailing while, its unguarded parentheses and a separated terminator stay at the do baseline.
            (
                SyntaxKind.WhileKeyword
                or SyntaxKind.OpenParenToken
                or SyntaxKind.CloseParenToken
                or SyntaxKind.SemicolonToken,
                DoStatementSyntax
            )
                => (parent, 0),

            // Unguarded using parentheses and a stacked using body stay at the using baseline.
            (
                SyntaxKind.OpenParenToken
                or SyntaxKind.CloseParenToken
                or SyntaxKind.UsingStatement,
                UsingStatementSyntax
            )
                => (parent, 0),

            // Unguarded lock parentheses and a stacked lock body stay at the lock baseline.
            (
                SyntaxKind.OpenParenToken
                or SyntaxKind.CloseParenToken
                or SyntaxKind.LockStatement,
                LockStatementSyntax
            )
                => (parent, 0),

            // Unguarded fixed parentheses and a stacked fixed body stay at the fixed baseline.
            (
                SyntaxKind.OpenParenToken
                or SyntaxKind.CloseParenToken
                or SyntaxKind.FixedStatement,
                FixedStatementSyntax
            )
                => (parent, 0),

            // A separated return, throw, yield, break, continue or goto terminator stays at the statement baseline.
            (
                SyntaxKind.SemicolonToken,
                ReturnStatementSyntax
                or ThrowStatementSyntax
                or YieldStatementSyntax
                or BreakStatementSyntax
                or ContinueStatementSyntax
                or GotoStatementSyntax
            )
                => (parent, 0),

            // A labeled statement's separated colon and statement keep its statement level; the host places the
            // label itself one level left.
            (_, LabeledStatementSyntax) => (parent, 0),

            // Unguarded foreach parentheses stay at the foreach baseline.
            (SyntaxKind.OpenParenToken or SyntaxKind.CloseParenToken, CommonForEachStatementSyntax)
                => (parent, 0),

            // A foreach expression inline after a line-leading in continues the in line.
            (_, CommonForEachStatementSyntax statement)
                when part == statement.Expression && !isFirstCodeOnLine && IsFirstCodeOnLine(statement.InKeyword)
                => (statement.InKeyword, 0),

            // A foreach name separated from its type by protective trivia continues the type.
            (SyntaxKind.IdentifierToken, ForEachStatementSyntax statement)
                when isFirstCodeOnLine
                => (statement.Type, 1),

            // Unguarded for parentheses stay at the for baseline.
            (SyntaxKind.OpenParenToken or SyntaxKind.CloseParenToken, ForStatementSyntax)
                => (parent, 0),

            // Separated initializer and incrementor entries after the first continue their section.
            (_, ForStatementSyntax statement)
                when isFirstCodeOnLine && IsLaterForListEntry(statement, part)
                => (parent, 2),

            // Switch braces and unguarded parentheses stay at the switch baseline.
            (
                SyntaxKind.OpenBraceToken
                or SyntaxKind.CloseBraceToken
                or SyntaxKind.OpenParenToken
                or SyntaxKind.CloseParenToken,
                SwitchStatementSyntax
            )
                => (parent, 0),

            // Later labels stay at the section baseline.
            (
                SyntaxKind.CaseSwitchLabel
                or SyntaxKind.CasePatternSwitchLabel
                or SyntaxKind.DefaultSwitchLabel,
                SwitchSectionSyntax
            )
                => (parent, 0),

            // A line-leading switch keyword continues one level in, as with does, whether its governing expression
            // is single-line or multiline.
            (SyntaxKind.SwitchKeyword, SwitchExpressionSyntax)
                => (parent, isFirstCodeOnLine ? 1u : 0u),

            // The braces follow a line-leading switch keyword's line, otherwise the expression baseline; arms and
            // commas use one level beyond the opener.
            (SyntaxKind.OpenBraceToken or SyntaxKind.CloseBraceToken, SwitchExpressionSyntax switchExpression)
                => IsFirstCodeOnLine(switchExpression.SwitchKeyword)
                    ? (switchExpression.SwitchKeyword, 0u)
                    : (parent, 0u),

            (SyntaxKind.SwitchExpressionArm or SyntaxKind.CommaToken, SwitchExpressionSyntax switchExpression)
                => (switchExpression.OpenBraceToken, 1),

            // An arm result after a leading arrow follows the arrow's line, one level in when separated.
            (_, SwitchExpressionArmSyntax arm)
                when part == arm.Expression
                    && IsFirstCodeOnLine(arm.EqualsGreaterThanToken)
                => (arm.EqualsGreaterThanToken, isFirstCodeOnLine ? 1u : 0u),

            // A separated label colon and when clause stay at the label baseline.
            (SyntaxKind.ColonToken, SwitchLabelSyntax)
                or (SyntaxKind.WhenClause, CasePatternSwitchLabelSyntax)
                => (parent, 0),

            (SyntaxKind.TypeParameterConstraintClause, _)
                => isFirstCodeOnLine
                    ? (GetDeclarationNameComponent(parent), 1u)
                    : (GetPrecedingDirectComponent(parent, part), 0u),

            // A parameter list separated from a multiline lambda return type continues at the type's own start.
            (SyntaxKind.ParameterList, ParenthesizedLambdaExpressionSyntax { ReturnType: { } returnType })
                when isFirstCodeOnLine && returnType.IsMultilineReturnType(_cancellationToken)
                => (returnType, 0),

            // A leading lambda arrow continues the line where the parameter list or parameter starts.
            (SyntaxKind.EqualsGreaterThanToken, ParenthesizedLambdaExpressionSyntax lambda)
                when isFirstCodeOnLine
                => (lambda.ParameterList, 1),

            (SyntaxKind.EqualsGreaterThanToken, SimpleLambdaExpressionSyntax lambda)
                when isFirstCodeOnLine
                => (lambda.Parameter, 1),

            // A separated expression below a leading arrow continues the arrow's line.
            (_, LambdaExpressionSyntax lambda)
                when isFirstCodeOnLine
                    && part == lambda.ExpressionBody
                    && IsFirstCodeOnLine(lambda.ArrowToken)
                => (lambda.ArrowToken, 1),

            // An inline expression after a leading arrow shares the arrow's line.
            (_, LambdaExpressionSyntax lambda)
                when part == lambda.ExpressionBody
                    && IsFirstCodeOnLine(lambda.ArrowToken)
                => (lambda.ArrowToken, 0),

            // After a multiline signature, a leading arrow continues the line where the parameter list starts.
            (
                SyntaxKind.ArrowExpressionClause,
                MethodDeclarationSyntax
                or LocalFunctionStatementSyntax
                or ConstructorDeclarationSyntax
                or OperatorDeclarationSyntax
                or ConversionOperatorDeclarationSyntax
                or IndexerDeclarationSyntax
            )
                when isFirstCodeOnLine
                    && parent.GetSignatureList() is { } signatureList
                    // Siblings visited before the arrow, such as a parameter list that chopped, have their latest shape.
                    && WithLatestSiblings(parent, GetChildOrdinal(parent, part), ContextMode.Layout)
                        .HasMultilineSignature(_cancellationToken)
                => (signatureList, 1),

            // A trailing arrow continues the line it ends, which may itself be a header continuation.
            (
                SyntaxKind.ArrowExpressionClause,
                MethodDeclarationSyntax
                or LocalFunctionStatementSyntax
                or ConstructorDeclarationSyntax
                or DestructorDeclarationSyntax
                or OperatorDeclarationSyntax
                or ConversionOperatorDeclarationSyntax
            )
                when !isFirstCodeOnLine
                => (GetPrecedingDirectComponent(parent, part), 0),

            (
                not SyntaxKind.ArrowExpressionClause,
                MethodDeclarationSyntax
                or LocalFunctionStatementSyntax
                or DelegateDeclarationSyntax
                or ConstructorDeclarationSyntax
                or DestructorDeclarationSyntax
                or OperatorDeclarationSyntax
                or ConversionOperatorDeclarationSyntax
            )
            or (SyntaxKind.IdentifierToken, BaseTypeDeclarationSyntax)
                => (
                    Source: parent,
                    Offset: ConnectsAfterPartJoins(parent, GetFirstHeaderToken(parent), GetFirstToken(part)) ? 0u : 1u
                ),

            // A binary's operator and separated right operand sit at the unit's operator level.
            (_, BinaryExpressionSyntax binary)
                when IsBinaryOperatorOrRight(part, binary)
                    && (isFirstCodeOnLine || IsBinaryOperatorLineLeading(part, binary))
                => (parent, binary.GetOperatorExtraLevel(this)),

            // A binary pattern's operator and separated right operand sit at the unit's operator level.
            (_, BinaryPatternSyntax binaryPattern)
                when IsBinaryPatternOperatorOrRight(part, binaryPattern)
                    && (isFirstCodeOnLine || IsBinaryPatternOperatorLineLeading(part, binaryPattern))
                => (parent, binaryPattern.GetOperatorExtraLevel(this)),

            // A pattern joined to a leading is continues the is line.
            (_, IsPatternExpressionSyntax isPattern)
                when !isFirstCodeOnLine
                    && part == isPattern.Pattern
                    && IsFirstCodeOnLine(isPattern.IsKeyword)
                => (isPattern.IsKeyword, 0),

            // A conditional's leading ? and :, and a branch starting or following them on a line, sit one level
            // beyond the conditional's baseline.
            (_, ConditionalExpressionSyntax conditional)
                when part != conditional.Condition
                    && (isFirstCodeOnLine || IsConditionalOperatorLineLeading(part, conditional))
                => (parent, 1),

            // A separated query body aligns with a line-leading from; after an inline from it continues one level in.
            (SyntaxKind.QueryBody, QueryExpressionSyntax)
                when isFirstCodeOnLine
                => (parent, IsFirstCodeOnLine(GetPartWithParent(parent)) ? 0u : 1u),

            // Query clauses, select or group, and an into continuation share the query body's clause baseline;
            // a continuation's body continues that baseline.
            (_, QueryBodySyntax) or (SyntaxKind.QueryBody, QueryContinuationSyntax)
                => (parent, 0),

            // A join's into stays at the join's baseline.
            (SyntaxKind.JoinIntoClause, JoinClauseSyntax)
                => (parent, 0),

            // Separated in, on and by parts use the clause baseline + 1.
            (SyntaxKind.InKeyword or SyntaxKind.OnKeyword, FromClauseSyntax or JoinClauseSyntax)
                or (SyntaxKind.ByKeyword, GroupClauseSyntax)
                when isFirstCodeOnLine
                => (parent, 1),

            // Separated orderings and commas continue one level past the orderby line.
            (
                SyntaxKind.AscendingOrdering or SyntaxKind.DescendingOrdering or SyntaxKind.CommaToken,
                OrderByClauseSyntax orderBy
            )
                when isFirstCodeOnLine
                => (GetLineLeadingToken(orderBy.OrderByKeyword), 1),

            // A separated equals continues one level past the on line, even when the left key spans lines.
            (SyntaxKind.EqualsKeyword, JoinClauseSyntax join)
                when isFirstCodeOnLine
                => (GetLineLeadingToken(join.OnKeyword), 1),

            // Inside a query clause a separated part continues one level past the line it follows, so an operand
            // sits below its keyword; an inline part takes its line's level.
            (
                _,
                FromClauseSyntax
                or LetClauseSyntax
                or JoinClauseSyntax
                or WhereClauseSyntax
                or OrderByClauseSyntax
                or SelectClauseSyntax
                or GroupClauseSyntax
            )
                => isFirstCodeOnLine
                    ? (GetLineLeadingToken(GetFirstToken(part).GetPreviousToken()), 1u)
                    : (GetLineLeadingToken(GetFirstToken(part)), 0u),

            // A separated chained-assignment target after the first shares its enclosing target's level.
            (_, AssignmentExpressionSyntax assignment)
                when isFirstCodeOnLine
                    && part.AsNode() is AssignmentExpressionSyntax
                    && part == assignment.Right
                    && IsChainedAssignmentTarget(assignment)
                => (parent, 0),

            // A non-chained value after a leading operator follows the operator's line, one level in when separated.
            (_, AssignmentExpressionSyntax assignment)
                when part == assignment.Right
                    && IsFirstCodeOnLine(assignment.OperatorToken)
                    && (isFirstCodeOnLine || part.AsNode() is not AssignmentExpressionSyntax)
                => (assignment.OperatorToken, isFirstCodeOnLine ? 1u : 0u),

            // An inline access chain with hops takes the level of the line it starts on, so its hops lead their
            // lines one level beyond that line, such as after a foreach header's in.
            _ when !isFirstCodeOnLine
                    && part.AsNode() is ExpressionSyntax expression
                    && expression.IsHopChainRoot()
                => (GetLineLeadingToken(GetFirstToken(part)), 0),

            _ when !isFirstCodeOnLine
                => (parent, 0),

            (
                _,
                CompilationUnitSyntax
                or FileScopedNamespaceDeclarationSyntax
                or GlobalStatementSyntax
            )
                => (parent, 0),

            _ => (parent, 1)
        };
    }

    /// <summary>
    /// Resolves a part's structural relation, then applies the guarded control-flow parentheses offset.
    /// </summary>
    /// <example>
    /// For <c>while (a)</c>, returns the structural relation unchanged; see
    /// <see cref="ApplyGuardedParentheses"/> for the guarded case.
    /// </example>
    private (SyntaxNodeOrToken Source, uint Offset) GetIndentationRelation(SyntaxNodeOrToken part)
    {
        (SyntaxNodeOrToken Source, uint Offset) relation = GetStructuralRelation(part);

        return part.Parent is { } parent
            ? ApplyGuardedParentheses(parent, part, relation)
            : relation;
    }

    /// <summary>
    /// Moves guarded control-flow, catch-filter and keyword-operand parentheses one level in. When protective
    /// trivia keeps <c>(</c> below its keyword, <c>(</c> uses the statement, filter or expression baseline + 1, and
    /// parts after it through <c>)</c> resolve from <c>(</c> instead. Likewise, when protective trivia keeps
    /// <c>foreach</c> or <c>using</c> below <c>await</c>, <c>(</c> follows that keyword's line. Other relations,
    /// including bodies after <c>)</c>, are unchanged.
    /// </summary>
    /// <example>At statement level 2, <c>(</c> and <c>)</c> use level 3 and the condition level 4:
    /// <code>
    /// while // keep
    ///     (
    ///         a
    ///     )
    ///     M();
    /// </code>
    /// For <c>while (a)</c>, the relation is returned unchanged.
    /// </example>
    private (SyntaxNodeOrToken Source, uint Offset) ApplyGuardedParentheses(
        SyntaxNode parent,
        SyntaxNodeOrToken part,
        (SyntaxNodeOrToken Source, uint Offset) relation
    )
    {
        (SyntaxToken keyword, SyntaxToken openParen, SyntaxToken closeParen) =
            parent switch
            {
                IfStatementSyntax statement
                    => (statement.IfKeyword, statement.OpenParenToken, statement.CloseParenToken),
                WhileStatementSyntax statement
                    => (statement.WhileKeyword, statement.OpenParenToken, statement.CloseParenToken),
                DoStatementSyntax statement
                    => (statement.WhileKeyword, statement.OpenParenToken, statement.CloseParenToken),
                ForStatementSyntax statement
                    => (statement.ForKeyword, statement.OpenParenToken, statement.CloseParenToken),
                SwitchStatementSyntax statement
                    => (statement.SwitchKeyword, statement.OpenParenToken, statement.CloseParenToken),
                CommonForEachStatementSyntax statement
                    => (statement.ForEachKeyword, statement.OpenParenToken, statement.CloseParenToken),
                UsingStatementSyntax statement
                    => (statement.UsingKeyword, statement.OpenParenToken, statement.CloseParenToken),
                LockStatementSyntax statement
                    => (statement.LockKeyword, statement.OpenParenToken, statement.CloseParenToken),
                FixedStatementSyntax statement
                    => (statement.FixedKeyword, statement.OpenParenToken, statement.CloseParenToken),
                CatchFilterClauseSyntax filter
                    => (filter.WhenKeyword, filter.OpenParenToken, filter.CloseParenToken),
#pragma warning disable RSEXPERIMENTAL006 // UnsafeExpressionSyntax is a preview Roslyn API.
                UnsafeExpressionSyntax expression
                    => (expression.Keyword, expression.OpenParenToken, expression.CloseParenToken),
#pragma warning restore RSEXPERIMENTAL006
                CheckedExpressionSyntax expression
                    => (expression.Keyword, expression.OpenParenToken, expression.CloseParenToken),
                SizeOfExpressionSyntax expression
                    => (expression.Keyword, expression.OpenParenToken, expression.CloseParenToken),
                TypeOfExpressionSyntax expression
                    => (expression.Keyword, expression.OpenParenToken, expression.CloseParenToken),
                DefaultExpressionSyntax expression
                    => (expression.Keyword, expression.OpenParenToken, expression.CloseParenToken),
                MakeRefExpressionSyntax expression
                    => (expression.Keyword, expression.OpenParenToken, expression.CloseParenToken),
                RefTypeExpressionSyntax expression
                    => (expression.Keyword, expression.OpenParenToken, expression.CloseParenToken),
                RefValueExpressionSyntax expression
                    => (expression.Keyword, expression.OpenParenToken, expression.CloseParenToken),
                _ => default
            };

        if (openParen.RawKind == 0)
        {
            return relation;
        }

        bool parenGuarded =
            !keyword.Span.ConnectsOnTheSameLineWith(openParen.Span, parent.SyntaxTree, _cancellationToken);

        SyntaxToken awaitKeyword =
            parent switch
            {
                CommonForEachStatementSyntax statement => statement.AwaitKeyword,
                UsingStatementSyntax statement => statement.AwaitKeyword,
                _ => default
            };

        // Protective trivia after await keeps foreach or using one level in; its parentheses follow that line.
        bool keywordGuarded =
            awaitKeyword.RawKind != 0
            && !awaitKeyword.Span.ConnectsOnTheSameLineWith(
                keyword.Span,
                parent.SyntaxTree,
                _cancellationToken
            );

        if (!parenGuarded && !keywordGuarded)
        {
            return relation;
        }

        if (part == openParen)
        {
            if (!keywordGuarded)
            {
                return (parent, 1);
            }

            return parenGuarded
                ? (keyword, 1u)
                : (keyword, 0u);
        }

        int start = GetFirstToken(part).SpanStart;

        bool inside =
            start > openParen.SpanStart
            && start <= closeParen.SpanStart;

        return inside && relation.Source == parent
            ? (openParen, relation.Offset)
            : relation;
    }

    private static bool IsBinaryPatternOperatorOrRight(SyntaxNodeOrToken part, BinaryPatternSyntax binary) =>
        part.IsNode
            ? part.AsNode() == binary.Right
            : part.AsToken() == binary.OperatorToken;

    /// <summary>
    /// Tests whether an inline right operand follows a binary-pattern operator that itself starts its line.
    /// </summary>
    /// <example>In <c>or (</c> on its own line, the parenthesized pattern inherits the operator's level.</example>
    private bool IsBinaryPatternOperatorLineLeading(SyntaxNodeOrToken part, BinaryPatternSyntax binary) =>
        part.IsNode && IsFirstCodeOnLine(binary.OperatorToken);

    private static bool IsBinaryOperatorOrRight(SyntaxNodeOrToken part, BinaryExpressionSyntax binary) =>
        part.IsNode
            ? part.AsNode() == binary.Right
            : part.AsToken() == binary.OperatorToken;

    /// <summary>
    /// Tests whether an inline right operand follows an operator that itself starts its line.
    /// </summary>
    /// <example>In <c>&amp;&amp; Check(x)</c> on its own line, <c>Check(x)</c> inherits the operator's level.</example>
    private bool IsBinaryOperatorLineLeading(SyntaxNodeOrToken part, BinaryExpressionSyntax binary) =>
        part.IsNode && IsFirstCodeOnLine(binary.OperatorToken);

    /// <summary>
    /// Tests whether an inline branch follows its <c>?</c> or <c>:</c> that itself starts its line.
    /// </summary>
    /// <example>In <c>: isB ? 2 : 0</c> on its own line, the nested conditional takes the <c>:</c> level.</example>
    private bool IsConditionalOperatorLineLeading(SyntaxNodeOrToken part, ConditionalExpressionSyntax conditional) =>
        part == conditional.WhenTrue
            ? IsFirstCodeOnLine(conditional.QuestionToken)
            : part == conditional.WhenFalse && IsFirstCodeOnLine(conditional.ColonToken);

    /// <summary>
    /// Tests whether an assignment is the assigned value of another assignment, using its registered
    /// immediate-parent context when it has been replaced.
    /// </summary>
    /// <example>
    /// In <c>first = second = third = 0</c>, true for <c>second = …</c> and <c>third = 0</c>; false for the
    /// outermost assignment.
    /// </example>
    private bool IsChainedAssignmentTarget(AssignmentExpressionSyntax assignment) =>
        GetPartWithParent(assignment).AsNode() is { Parent: AssignmentExpressionSyntax outer } contextual
        && outer.Right == contextual;

    /// <summary>Tests whether a part is an initializer or incrementor entry after its list's first entry.</summary>
    /// <example>In <c>for (i = 0, j = n; i &lt; j; i++, j--)</c>, true for <c>j = n</c> and <c>j--</c> only.</example>
    private static bool IsLaterForListEntry(ForStatementSyntax statement, SyntaxNodeOrToken part) =>
        part.AsNode() is ExpressionSyntax expression
        && (
            statement.Initializers.IndexOf(expression) > 0
            || statement.Incrementors.IndexOf(expression) > 0
        );

    /// <summary>Returns the first code token on the line holding the supplied token.</summary>
    /// <example>For <c>CompareTo</c> in <c>value</c> / <c>.CompareTo // guard</c>, returns the dot.</example>
    /// <summary>
    /// Returns the token leading the line where a generic name's identifier sits. After an inline qualifying dot,
    /// the line continues the qualifier's current layout, so a qualifier visited before this name is read in its
    /// replaced form.
    /// </summary>
    /// <example>After the qualifier <c>System.Collections</c> / <c>.Generic</c> joins, <c>List</c> in
    /// <c>.Generic.List&lt;int&gt;</c> leads from <c>System</c>, not from the original <c>.</c> line.</example>
    private SyntaxToken GetNameLineLeadingToken(GenericNameSyntax name)
    {
        GenericNameSyntax contextual = (GenericNameSyntax)Contextualize(name, name, ContextMode.Layout).AsNode()!;

        return GetLineLeadingToken(contextual.Identifier);
    }

    private SyntaxToken GetLineLeadingToken(SyntaxToken token)
    {
        SyntaxToken leading = token;

        for (
            SyntaxToken previous = leading.GetPreviousToken();
            previous.RawKind != 0
            && previous.Span.ConnectsOnTheSameLineWith(leading.Span, token.SyntaxTree!, _cancellationToken);
            previous = leading.GetPreviousToken()
        )
        {
            _cancellationToken.ThrowIfCancellationRequested();
            leading = previous;
        }

        return leading;
    }

    private SyntaxNodeOrToken GetPrecedingDirectComponent(SyntaxNode parent, SyntaxNodeOrToken part)
    {
        SyntaxNodeOrToken preceding = parent;

        // Attachment inherits a sibling's resolved start, never a closing line inside its interior.
        foreach (SyntaxNodeOrToken component in parent.ChildNodesAndTokens())
        {
            _cancellationToken.ThrowIfCancellationRequested();

            if (component == part)
            {
                break;
            }

            preceding = component;
        }

        return preceding;
    }

    private static SyntaxNodeOrToken GetDeclarationNameComponent(SyntaxNode declaration)
        => declaration switch
        {
            MethodDeclarationSyntax method => method.Identifier,
            LocalFunctionStatementSyntax function => function.Identifier,
            TypeDeclarationSyntax type when type.Identifier.RawKind != 0 => type.Identifier,
            DelegateDeclarationSyntax @delegate => @delegate.Identifier,
            _ => declaration
        };

    /// <summary>
    /// Finds the first non-attribute token of an attributed host so its header shares the host's
    /// structural start, independently of breaks inside preceding attribute lists.
    /// Other nodes retain their ordinary first-token relationship; no syntax is changed.
    /// </summary>
    /// <example>
    /// For a parameter written as below, returns ref rather than the attribute opener:
    /// <code><![CDATA[
    /// [System.Runtime.InteropServices.In]
    /// ref int value
    /// ]]></code>
    /// For an unattributed parameter, int value returns int. A compilation unit containing only
    /// assembly attributes returns its EOF token, without imposing any EOF trivia requirements.
    /// </example>
    private static SyntaxToken GetFirstHeaderToken(SyntaxNode node)
    {
        SyntaxList<AttributeListSyntax> attributes = node.GetAttributeLists();

        return attributes.Count == 0
            ? node.GetFirstToken()
            : attributes[attributes.Count - 1].GetLastToken().GetNextToken();
    }

    private static SyntaxToken GetFirstToken(SyntaxNodeOrToken part)
        => part.IsNode ? part.AsNode()!.GetFirstToken() : part.AsToken();

    private static SyntaxToken GetLastToken(SyntaxNodeOrToken part)
        => part.IsNode ? part.AsNode()!.GetLastToken() : part.AsToken();

    /// <summary>Reports code-line placement independently of indentation columns and comment prefixes.</summary>
    /// <example>
    /// <code>
    /// class C : object { } // false for the colon
    /// class D
    ///     : object { }     // true for the colon
    /// </code></example>
    /// <summary>
    /// Tests whether two tokens of a declaration's header will share a line once the header's parts join their own
    /// breaks: every break between them sits inside a part whose owner will join it. A break between the
    /// declaration's own parts, or inside a part that stays multiline, keeps them apart. Read-only; asks parts
    /// through the multiline prediction dispatcher without a maximum width.
    /// </summary>
    /// <example>
    /// <code>
    /// int
    ///     [] M()       // int and M: true, the array type joins its rank break
    /// int
    ///     M()          // false: the method keeps its own break
    /// </code></example>
    private bool ConnectsAfterPartJoins(SyntaxNode declaration, SyntaxToken first, SyntaxToken last)
    {
        SyntaxToken token = first;

        while (token.SpanStart < last.SpanStart)
        {
            _cancellationToken.ThrowIfCancellationRequested();

            SyntaxToken next = token.GetNextToken();

            if (!token.Span.ConnectsOnTheSameLineWith(next.Span, declaration.SyntaxTree, _cancellationToken))
            {
                SyntaxNode owner = token.Parent!.AncestorsAndSelf().First(node => node.Span.Contains(next.Span));

                if (owner == declaration || owner.WillBeMultiline(UnboundedOptions, this, _cancellationToken))
                {
                    return false;
                }
            }

            token = next;
        }

        return true;
    }

    private bool IsFirstCodeOnLine(SyntaxNodeOrToken part)
    {
        SyntaxToken first = GetFirstToken(part);
        SyntaxToken previous = first.GetPreviousToken();

        return previous.RawKind == 0
            || !previous.Span.ConnectsOnTheSameLineWith(first.Span, part.Parent!.SyntaxTree, _cancellationToken);
    }

    /// <summary>
    /// A part's indentation level, its first snapshot, which holds its place in the enclosing context, and its
    /// latest snapshot. Every snapshot of the part shares one state.
    /// </summary>
    private sealed class State(uint indentCount, SyntaxNodeOrToken original, SyntaxNodeOrToken latest)
    {
        internal uint IndentCount { get; } = indentCount;

        internal SyntaxNodeOrToken Original { get; } = original;

        internal SyntaxNodeOrToken Latest { get; set; } = latest;

        /// <summary>The separator that width queries from inside the first part read the break after it as.</summary>
        internal SyntaxTriviaList? FirstPartWidthSeparator { get; set; }
    }

    /// <summary>How a rebuilt context treats siblings: layout sees all latest snapshots; width skips expansions.</summary>
    private enum ContextMode
    {
        Layout,
        Width
    }

    private sealed class SyntaxPartComparer : IEqualityComparer<SyntaxNodeOrToken>
    {
        internal static SyntaxPartComparer Instance { get; } = new();

        private SyntaxPartComparer()
        {
        }

        public bool Equals(SyntaxNodeOrToken x, SyntaxNodeOrToken y)
            => x.IsNode && y.IsNode
                ? ReferenceEquals(x.AsNode(), y.AsNode())
                : x == y;

        public int GetHashCode(SyntaxNodeOrToken obj)
            => obj.IsNode
                ? System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj.AsNode())
                : obj.AsToken().GetHashCode();
    }
}

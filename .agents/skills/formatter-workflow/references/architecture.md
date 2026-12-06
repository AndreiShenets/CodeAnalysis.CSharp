# Formatter architecture

## Pipeline

Formatting and analysis run as a 4-stage pipeline over the original, unmodified connected Roslyn `SyntaxTree`. Edits to token gaps and raw-string tokens are recorded in an internal flat gap table rather than rewriting syntax nodes mid-pass:

1. **Inline spacing:** normalize same-line whitespace-only gaps across the tree in one flat pass.
2. **Unconditional Joining:** apply all width-free whitespace-only joins across the tree before layout starts.
3. **Coupled layout and Structural baseline indentation:** traverse the tree top-down, children left to right (swapping competing horizontal width pairs via `GetWidthPriorityPair` so the rightmost eligible construct reduces first without sibling masking), applying **Expansion**, **Chopping**, **Width reduction**, and structural indentation in place in the gap table. Optional bottom-up `FormatAfterChildren` runs after children finish for container spacing / blank-line reconciliation.
4. **Materialization / Diagnostics:**
   - **Code fix:** emit one sorted, non-overlapping batch of `TextChange`s for every gap and raw-string token whose final text differs from the original source, applied once to the document `SourceText`. Fix All formats each affected document once per invocation.
   - **Analysis:** stages 1 and 2 prepare the whole tree once, recording each node's written gaps; then visit nodes top-down, running each node's Stage 3 `ReformatLayout` from a checkpoint. When any gap or token the node wrote in Stage 1, 2, or 3 differs from the original source, roll back its Stage 3 layout, report the node, and skip its subtree (pruned to `FilterSpan` when provided). An unchanged layout is kept so descendants see restored breaks. No `FormatAfterChildren` escalation, so diagnostics stay on the smallest meaningful syntax node.

## Syntax-owner contract

Every `Supported construct` is implemented as a stateless singleton inheriting `SyntaxFormatter<TNode> : ISyntaxFormatter` (`netstandard2.0`-compatible; seven virtual methods):

```csharp
internal interface ISyntaxFormatter
{
    void NormalizeInlineSpacing(SyntaxNode node, FormatContext context);
    void Join(SyntaxNode node, FormatContext context);
    void ReformatLayout(SyntaxNode node, FormatContext context);
    void FormatAfterChildren(SyntaxNode node, FormatContext context);
    bool WillBeMultiline(SyntaxNode node, FormatContext context, bool includeWidth);
    (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        SyntaxNode parent,
        SyntaxNodeOrToken child,
        FormatContext context
    );
    (SyntaxNode Left, SyntaxNode Right)? GetWidthPriorityPair(SyntaxNode node, FormatContext context);
}

internal abstract class SyntaxFormatter<TNode> : ISyntaxFormatter
    where TNode : SyntaxNode
{
    protected virtual void NormalizeInlineSpacing(TNode node, FormatContext context) { }
    protected virtual void Join(TNode node, FormatContext context) { }
    protected virtual void ReformatLayout(TNode node, FormatContext context) { }
    protected virtual void FormatAfterChildren(TNode node, FormatContext context) { }

    protected virtual bool WillBeMultiline(TNode node, FormatContext context, bool includeWidth) =>
        context.IsMultilineByDirectParts(node, includeWidth);

    protected virtual (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        TNode parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) => context.IsLineLeading(child) ? (parent, 1u) : (parent, 0u);

    protected virtual (SyntaxNode Left, SyntaxNode Right)? GetWidthPriorityPair(
        TNode node,
        FormatContext context
    ) => null;
}
```

- **`NormalizeInlineSpacing` (Stage 1):** set same-line whitespace-only gap separators owned by `node`.
- **`Join` (Stage 2):** apply unconditional whitespace-only joins owned by `node`.
- **`ReformatLayout` (Stage 3, top-down):** apply expansion, chopping, width reduction, and structural indentation on `node`'s owned boundaries before its children format.
- **`FormatAfterChildren` (Stage 3, bottom-up, optional):** reconcile container spacing or blank lines after children expand. Never escalates a child's change onto an enclosing container during analysis.
- **`WillBeMultiline`:** predict whether `node` will be multiline from its own layout rules (including its width steps when `includeWidth` is `true`) and direct-child queries through `FormatContext`. Unsupported kinds keep their breaks, answering from their current span or any direct child's prediction. An owner uses the same predicate for its own decisions.
- **`GetChildBaseline`:** return `(Source, Offset)` for a direct child's `Structural baseline` relative to `parent`. The production default returns `(parent, 1u)` for `Line-leading code` and `(parent, 0u)` otherwise. `CompilationUnit` and `FileScopedNamespaceDeclaration` override to `(parent, 0u)`; override only where syntax placement rules differ. `FormatContext.GetBaseline` resolves baseline values uncached by walking `Parent` up the connected tree (caching only layout-independent shared-beginning roots).
- **`GetWidthPriorityPair`:** optionally return `(Left, Right)` for competing horizontal children so Stage 3 visits `Right` before `Left` (default `null` = left-to-right).
- **`FormatterRegistry`:** maps each supported `SyntaxKind` to its singleton `ISyntaxFormatter`, indexed by `SyntaxKind` for $O(1)$ dispatch.

## Ownership

- **Syntax formatters** own triggers, action order, inline spacing, joining, layout/width policy, multiline prediction, direct-child baselines, and edits to their node's tokens/trivia and immediate-child placement. Direct list entries are immediate children; their interiors belong to their own owners.
- **Child formatting:** Stage 3 traversal invokes each child's own formatter. Parent formatters place immediate children and query them read-only through `FormatContext`, leaving child interior formatting to the child's owner. Repair missing child support in the child's formatter.
- **Read-only queries and explicit layout:** formatters stay stateless and interact with the tree exclusively through `FormatContext` operations (reusing `BoundaryLayout`). They observe only their own node and immediate children.
- **Inspection exceptions:** parent/ancestor inspection and parent-type branching require strong justification and explicit human approval before implementation. Show the concrete case, why `FormatContext` queries are insufficient, and the smallest observation scope. Extending approved scope requires review.
- **The engine** owns token/gap storage, stage orchestration, frozen regions, rollback diagnostic attribution, and `TextChange` materialization. It also owns error and suppression guards: a file with an error-severity parser diagnostic is not formatted; compile-error nodes and `#pragma warning disable ASCA0001` regions (including both bordering gaps) stay frozen; warning-severity diagnostics (`#warning`) do not block formatting, so formatters add no `ContainsDiagnostics` checks.
- **Invisible wrappers** pass the structural baseline through unchanged, with no independent formatting or diagnostic attribution; traversal still invokes their supported children.
- **No ad-hoc scheduling:** syntax-specific pipelines and width decisions stay in formatters and shared syntax-family helpers, not per-kind engine loops or multi-pass convergence retries.

## Implementation shape

- **Syntax-class grouping:** define behavior/support per `SyntaxKind`; group implementation, tests, and delivery by concrete Roslyn `*Syntax` class. Use one `SyntaxFormatter<TNode>` singleton and test suite for all kinds of that class (`RecordDeclarationSyntax` covers `RecordDeclaration` and `RecordStructDeclaration`, registering both kinds in `FormatterRegistry`). A shared base class does not combine concrete classes.
- Cover shared behavior once, representing each supported kind plus distinct behavior or registration/dispatch. Record deferred/unsupported scope.
- Place one formatter per concrete syntax class, keeping its singleton, contract overrides, and local helpers together; split only for readability.
- Reuse `FormatContext` operations and shared syntax-family helpers (delimited comma-separated lists, control-flow statements/headers/bodies, declaration headers/bodies/members, type declarations) before adding new helpers. Callers still select eligible boundaries; similar short local logic alone needs no extraction.
- **Indentation diagnosis:** trace the actual failing Verify case: queried part → line-leading status → `GetChildBaseline` `(Source, Offset)` chain up the connected tree → resolved baseline. Check [common rules](common-rules.md#structural-layout) and `GetChildBaseline` overrides before changing shared baseline logic. Isolated probes supplement, not replace, this trace.
- Preserve readable code that fits the design. For internal engine mechanics and shared helpers, consult [implementation notes](implementation-notes.md#shared-mechanisms) within these ownership constraints.

## Operation documentation

Explain intentional current behavior in production-ready comments. Keep status, history, review checkpoints, and temporary-work narration in issues/PRs.

Use example-first XML comments on syntax-related methods, including private helpers. Explain purpose, observation/edit boundaries, non-obvious preservation, and required context/options. Trivial wrappers and configuration/test plumbing need no boilerplate.

Show the operation's own effect: complete Before/After examples for transformations, both predicate outcomes, or query input/results. When barriers prevent a transformation, include an unchanged example identifying the barrier. Update examples with behavior.

## Enforcement

- **Automated checks:** a registry-completeness test asserts that every node kind Roslyn defines, except the test-only `UnsupportedKinds.All` exclusions, has a `FormatterRegistry` entry with a matching `TNode` type.
- **Review enforcement:** behavioral ownership, stage ordering, and inspection exceptions are enforced by review. Output tests neither establish ownership nor grant exceptions. Before changing a principle or adding an exception, present the conflict to the human and record approved scope.
- For each claimed architectural exception, quote the human's approval, cite its source, and state its scope. Reviewers verify the source rather than the implementer's interpretation. Test approval or "implement it" alone grants no exception.
- Review the full formatter call sequence across all contract methods and shared helpers against agreed ownership and stage order. Hiding a pipeline in a helper or parent formatter does not establish ownership. Keep kind-specific decisions and deferred work in the owning issue/PR.

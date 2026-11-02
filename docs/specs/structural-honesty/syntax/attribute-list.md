# AttributeList: Retained Non-Root Requirements

## Sources And Scope

CompilationUnit-hosted AttributeList tests were human-approved at `a50a4f6` in [#313](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/313). Their detailed spec is retired in favor of the [active executable tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AttributeList/). Root exterior placement is owned by the [CompilationUnit tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/CompilationUnit/). Implementation review remains pending.

This document retains only requirements for deferred non-root hosts and their interactions under [#261](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261). Skipped tests are retained fixtures, not completed migration or independently approved future-host coverage. Re-enable relevant integration cases during each owning host's top-down migration; reuse common behavior rather than duplicating it per host.

Applicable hosts include valid attributed declarations and members (including enum members and accessors), local functions, parameters, type parameters, and parenthesized lambdas. Include otherwise unformatted hosts such as indexer parameters, and extension type parameters and receivers. Parser acceptance alone does not establish a valid attributed host; retain the shared compiling-source boundary.

Use the formatter skill's [common defaults](../../../../.agents/skills/formatter-workflow/references/common-rules.md) and [architecture reference](../../../../.agents/skills/formatter-workflow/references/architecture.md), and the [glossary](../../../../GLOSSARY.md). Retained behavioral requirements do not authorize legacy parent inspection or descendant previews.

## Canonical Boundaries

Common list-interior behavior is owned by the approved tests, not repeated here:

| Requirement | Durable home |
| --- | --- |
| Compact acceptance, authored multiline shape, inline/detached targets and closing baseline | [LayoutTests.cs](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AttributeList/LayoutTests.cs) |
| Target/name/argument ownership and supported descendant traversal | [LayoutTests.Ownership.cs](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AttributeList/LayoutTests.Ownership.cs) |
| Interior gap removal, guarded comma joining, comments, directives, disabled text and trailing commas | [TriviaTests.cs](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AttributeList/TriviaTests.cs), [common list rule](../../../../.agents/skills/formatter-workflow/references/common-rules.md#structural-layout) |
| Interior width expansion, retained compact neighbors, exhaustion | Active cases in [WidthTests.cs](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AttributeList/WidthTests.cs), [WidthTests.Boundaries.cs](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AttributeList/WidthTests.Boundaries.cs), [WidthTests.Context.cs](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AttributeList/WidthTests.Context.cs) |
| Root target/entry baselines and replacement context | Active cases in [WalkerTests.cs](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AttributeList/WalkerTests.cs) |
| Generic width/configuration/trivia mechanics | [Shared extension tests](../../../../tests/CodeAnalysis.CSharp.Tests/Extensions/) |

The remaining non-root mapping is structural: the containing owner establishes host baseline **H**, and list opener baseline **B** equals H. Untargeted lists, unavailable as valid root fixtures, place entries and protected standalone commas at B + 1 and the closer at B. Inline-target and detached-target behavior reuse the approved common cases at the supplied baseline. Attribute arguments remain `AttributeArgumentListSyntax`; invocation argument-list rules do not apply merely because both use parentheses.

## Host-Owned Exterior Placement

These requirements apply to non-root hosts. The containing construct places the first list start; the attributed host owns inter-list and final-list / following-code boundaries. List interiors remain delegated.

Consider only lists belonging to one host. Split its entire exterior sequence when:

- The span from the first `[` through the first following non-attribute token crosses physical lines. Breaks inside lists, delegated children, comments, targets, or the final boundary count.
- The host's span from its first non-attribute token through its last token is multiline, excluding exterior leading/trailing trivia. Header, body, initializer, delegated-child, comment and literal breaks count. Reconcile breaks introduced by actual child formatting in the same fix.
- A relevant current full line exceeds `max_line_length` and exterior splitting is an applicable width reduction.

In split form, subsequent lists and the first following non-attribute token start on separate code lines at H. Keep the first list's parent-established start. Split the whole sequence even if a smaller change would fit. Trailing comments remain attached; standalone exterior comments precede the following part at H.

Preserve order, list partitioning, exterior blank-line grouping, documentation, and authored exterior code-line separation. Never merge or subdivide lists. A short wholly inline sequence on a single-line host remains accepted. Attribute-only multiline content does not itself make the remaining host/header/body multiline or require moving a compact body. An exterior split alone does not expand short list interiors.

Apply these exterior operations even when the host has no broader formatter. They do not authorize changing unrelated header/body components, sibling declarations, or delegated interiors.

Before:

```csharp
[System.Obsolete][System.Serializable] struct S
{
    int value;
}
```

After:

```csharp
[System.Obsolete]
[System.Serializable]
struct S
{
    int value;
}
```

## Parent Cooperation And Width Processing

1. Establish containing-parent placement, required joins, owned indentation/trivia, and already-multiline child layout. Reconcile exterior splitting and structural baselines before width-only decisions.
2. Apply width-triggered whole-sequence exterior splitting before the host's ordinary header/body width fallbacks. Remeasure current full lines; a sufficient split leaves accepted compact bodies and short list interiors unchanged.
3. Apply remaining host width steps under their owners. Reconcile actual child/host changes and supported containing-list placement before further width decisions.
4. Apply the approved interior-width behavior using the resulting context. Across eligible lists, process right to left, remeasuring and stopping when relevant lines fit. Do not infer this ordering from fixtures that only prove independent list expansion.
5. Reconcile resulting placement and baselines in the same fix. Multiline parameter/type-parameter entries trigger their containing lists' canonical shapes. Those lists own entry starts, not internal attribute boundaries; recalculate H/B and target offsets after actual movement.

For exterior width, measure current full lines intersecting the first `[` through the first following non-attribute token. Preserve current prefixes/suffixes through actual placement, including lambda field prefixes and otherwise unsupported indexer contexts. Unrelated lines and missing parent placement do not justify compensating attribute transformations.

Parent-requested and independently initiated formatting must converge in one fix. Cooperate through actual changes without previews or bulk descendant shifts. Apply the shared exhausted-width rule; missing broader host support does not disable specified exterior operations or authorize new header/body behavior.

## Test Contract

Use the [formatter workflow](../../../../.agents/skills/formatter-workflow/SKILL.md) when resuming a host. Retained obligations are:

- Valid host applicability and ownership of first-list starts, inter-list/final-header boundaries, exterior grouping, neighboring declarations, and unrelated host components.
- Untargeted non-root lists; return and other valid targets; common interior behavior at nonzero baselines without duplicate mechanics/configuration suites.
- Authored and child-introduced host multiline triggers, including header/body/initializer/comment/literal/terminator breaks; compact counterparts and preservation of compact bodies for attribute-only breaks.
- Exterior-before-host-width ordering, full-sequence splitting, subsequent interior expansion, stopping/exhaustion, and actual-context prefixes/suffixes.
- Parameter/type-parameter containing-list expansion and rebaselining, detached-target offsets, independent versus parent-requested cooperation, and no bulk interior movement.

Candidate integration fixtures remain skipped in `HostTests*.cs`, `WidthTests.Placement.cs`, non-root cases of `WidthTests.cs`/`WidthTests.Context.cs`, `LayoutTests.Ownership.cs`, and `WalkerTests.cs`. Consolidate overlaps when each host is reviewed. Deferred UTF-16 mechanics belong in shared width coverage rather than another host-specific suite. Common safety/configuration coverage remains at its shared seam.

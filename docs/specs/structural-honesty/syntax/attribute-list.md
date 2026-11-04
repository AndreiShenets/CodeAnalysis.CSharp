# AttributeList: Retained Non-Root Requirements

## Sources And Scope

CompilationUnit-hosted AttributeList tests were human-approved at `a50a4f6` in [#313](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/313), with implementation approved at `6a479ea` and merged as `07162ac`. Their detailed spec is retired in favor of the [active executable tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AttributeList/). Root exterior placement is owned by the [CompilationUnit tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/CompilationUnit/).

This document retains only requirements for non-root hosts and their interactions, reconciled under [#360](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/360) after the scoped completion of [#261](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261). Skipped tests are candidate evidence, not completed migration, independently approved future-host coverage, or proof of defects. Review/consolidate distinct claims against current concrete owners before re-enabling anything; a host migration's closure alone is insufficient.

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

Candidate integration fixtures remain skipped in `HostTests*.cs`, `WidthTests.Placement.cs`, non-root cases of `WidthTests.cs`/`WidthTests.Context.cs`, and `WalkerTests.cs`. Consolidate overlaps when each distinct claim is reviewed. Generic UTF-16 mechanics already have active shared coverage; common safety/configuration coverage remains at its shared seam.

## Reconciliation Checkpoint (#360)

Prepared for human test/accounting review, **not approved retirement or all-host delivery**. Baseline `8095df3` contains audit snapshot `04bc060` plus #354/#355; those two later merges do not change AttributeList source/tests. Since #313, #323 moved the suite to `Syntax/AttributeList`, #327 enabled the enum-sequence case, #347/#348 removed the field/enum-member sequence duplicates respectively, and #351 updated shared closer-comment placement. The audit's 69 explicit Skip attributes are a source count, not an execution result.

### Retained requirements by owner

| Retained requirement | Current home / disposition |
| --- | --- |
| Valid non-root applicability; host baseline H; first-list start | Common host/structural defaults; concrete container/host owns placement. No list-level host matrix. |
| Untargeted entries/protected commas B+1, closer B; return/other targets at nonzero B | Existing `LayoutTests.Fix_detached_target_keeps_two_entry_levels`, `TriviaTests.Fix_interentry_comments_protect_comma_separation_but_not_blank_lines`, and walker offsets supply the common operations. The return-target fixture already existed at `0b2bebb` before #313 converted it to the root host. Do not duplicate these operations merely for another host/target/baseline combination; the retained concrete-host placement interactions below remain accounted separately. No missing list operation is established. |
| Other list interiors, delegated target/name/attribute arguments, protected trivia, safety and settings | Existing approved Layout/Ownership/Trivia/Width tests and shared extension/binder/root-safety suites above. AttributeArgumentList is not invocation ArgumentList. No additional mechanics matrix. |
| Whole-sequence splitting, authored grouping/order/partition, compact acceptance, attribute-only multiline exclusion | Host-owned. Reviewed `HostTests`/`LayoutTests` in ClassDeclaration, StructDeclaration, InterfaceDeclaration, RecordDeclaration, EnumDeclaration, DelegateDeclaration, MethodDeclaration, ConstructorDeclaration, FieldDeclaration and EnumMemberDeclaration cover their selected owned scopes; unmigrated hosts remain with the owners below. These suites do not certify every old composition fixture. |
| Host multiline header/body/initializer/comment/literal/terminator triggers, including actual child changes | Host observes the actual child snapshot; child expansion stays in child suites. Reviewed parent fixtures use preformatted children. Block/ArrowExpressionClause/EqualsValueClause and other child interiors are not AttributeList work. |
| Exterior before host width, whole-sequence split, remeasurement/stopping | Reviewed host `WidthTests` above (for example Class/Struct/Record `Fix_attribute_exterior_width_stops_before_body_placement`, Method `Fix_attribute_separation_satisfies_width_before_body_movement_or_parameter_chopping`, Constructor `Fix_exterior_attribute_width_keeps_short_compact_body_inline_after_remeasurement`). Host ordering is not list-interior ordering. |
| Interior expansion and exhausted width | Approved AttributeList Width/Boundaries/Context cases; current full-line context must follow actual host placement. Remaining legacy inline contexts below are not proven defects and are not authority for parent-selected child formatting. |
| Across-list right-to-left reductions, current prefixes/suffixes, no unrelated-line compensation | Retained host/context claim. Existing independent root-list expansions do not prove across-list order. Lambda #37, parameter #32, type parameter #335 and other concrete hosts own their exterior decisions. The distinct class suffix-placement fixture is now active in ClassDeclaration WidthTests, with its stale diagnostic marker corrected and expected output unchanged; no class implementation or dependency is added. |
| Parameter/type-parameter entry starts, containing-list expansion and replacement baselines | ParameterList/TypeParameterList reviewed suites own starts; Parameter #32 and TypeParameter #335 own attribute-to-header boundaries. LocalFunction #132 and ExtensionBlock #131 retain their host interactions. Convergence means actual traversal/reconciliation, not permission to call child formatters from parents. |
| Full-line non-BMP measurement, including trailing trivia and exact/over-limit boundaries | Active `Extensions/MaxLineLengthExtensionsTests.Full_line_width_counts_a_non_bmp_character_as_two_utf16_units`, delivered in #333 (`2092f9b`), exercises both measurement entrypoints. No missing helper and no replacement test. ClassDeclaration `WidthTests.Fix_attribute_exterior_width_includes_trailing_comment` separately exercises host-owned placement without changing attribute interiors. |

### Complete skipped-group accounting

Paths below are relative to `tests/CodeAnalysis.CSharp.Tests/Syntax/`. The 65 remaining explicit skips are retained candidates, not 65 requested tests. Historical #261 skip links identify provenance only; this map supplies current ownership and review conditions. For reviewed host suites, the next step is claim-by-claim consolidation in #360, not reopening the closed host migration or assuming a missing operation. For open host owners, use their actual test-review checkpoint with preformatted child interiors. No issue closure automatically re-enables a fixture.

| File / exhaustive group | Count | Durable home or explicit remaining owner |
| --- | ---: | --- |
| AttributeList/HostTests.cs: struct/class/interface/record-class/record-struct/delegate/method/constructor sequence variants | 8 | Reviewed concrete-host suites named above. Preserve whole-sequence/final-boundary/compact-body claims; reconcile duplicates under #360 before removal. |
| Same: short inline host families; compact member families; exterior grouping/comments | 3 | Reviewed host compact/grouping fixtures plus shared trivia. Mixed-host fixtures remain unapproved consolidation candidates under #360; the human explicitly retained the short-inline-family fixture in #313. |
| Same: event field; property/indexer; accessor; event; local function; destructor/operator/conversion; lambda; indexer parameter | 11 | #183; #92; #145–#149 (one AccessorDeclaration class); #184; #132; #36/#33/#223; #37; #32 with bracketed-list #150 and indexer #92. Each host owns its exteriors, not list interiors. |
| AttributeList/HostTests.Multiline.cs: class/enum/record/delegate | 4 | Reviewed host suites. The old enum expectation predates enum-owned body formatting and is not current preservation authority. Parent triggers remain; do not replay child normalization. |
| Same: field initializer literal and host comment | 2 | FieldDeclaration Layout/Host tests own exterior placement; literal/comment mechanics and initializer interiors stay shared/#95. Distinct trigger accounting remains under #360, not a new field behavior request. |
| Same: event-field initializer; property/indexer; event/accessor; destructor/operator/conversion | 4 | #183; #92; #184 with #145–#149; #36/#33/#223. |
| Same: parameter default literal; variant type parameter | 2 | #32/#335 and reviewed containing-list starts; literal interiors remain protected. |
| Same: lambda body; child-block expansion of lambda/field; compact entries/lambda in multiline containers | 3 | #37, with #32/#335 for the mixed compact fixture. Field and Block own their distinct boundaries; no parent case may expand a child interior. |
| Same: multiline trailing comment outside compact struct | 1 | StructDeclaration owned span/exterior distinction and shared protected trivia; retain for #360 consolidation, not renewed all-host trivia coverage. |
| AttributeList/HostTests.ContainingLists.cs: parameter expansion and detached parameter target | 2 | Common list-owned shape/offsets are covered by existing Layout/Trivia/walker cases; containing-list starts remain ParameterList, parameter exteriors #32. The old composed movement is not implemented here. |
| Same: generic method/constraints after type-parameter movement | 1 | TypeParameterList/MethodDeclaration/TypeParameterConstraintClause reviewed boundaries; #335 owns entry interior. Candidate consolidation in #360, not a new method contract. |
| Same: delegate parameter attribute | 1 | ParameterList `Fix_parameter_starts_preserves_preformatted_attributes_and_delegated_interiors`; #32 owns parameter exterior. Coordinate existing delegate reconciliation #359 without editing its suite or creating a blocker. |
| AttributeList/WidthTests.cs: two method and two constructor exterior-before-fallback variants | 4 | Reviewed MethodDeclaration/ConstructorDeclaration WidthTests. Reconcile the exact fallback claim before removing historical candidates. |
| Same: struct below/at/above-limit and whole-sequence split | 4 | Shared width boundaries and reviewed StructDeclaration WidthTests; broader struct #236 if a genuinely distinct owned claim survives review. |
| AttributeList/WidthTests.Context.cs: accessor with property prefix | 1 | AccessorDeclaration #145–#149, property #92; authorized measurement scope is host-owned. |
| AttributeList/WidthTests.Placement.cs: lambda field-prefix boundary trio and field-attribute separation | 4 | Lambda #37 owns first-opener/current-prefix decisions; FieldDeclaration owns its own exterior only. #224 is retained one-fix provenance, not permission for a parent-driven child pipeline. |
| Same: indexer parameter prefix | 1 | #32 with #92/#150. Missing broader bracketed-list behavior does not authorize AttributeList compensation. |
| Same: method leading indentation and neighboring declaration width | 2 | Reviewed MethodDeclaration layout/width and `HostTests.Fix_adjacent_declaration_placement_does_not_wrap_fitting_method`; current placement precedes width. Old neighboring-declaration layout is not current container authority. |
| Same: type-parameter placement before nameof width | 1 | #335, TypeParameterList starts and ArgumentList's independent supported descendant formatting. Do not add an AttributeArgumentList formatter. |
| AttributeList/WalkerTests.cs: inline return target plus method header | 1 | Existing root target offsets and reviewed MethodDeclaration walker. Mixed header assertions remain a consolidation candidate under #360. |
| Same: parameter/type-parameter/lambda headers | 3 | #32/#335/#37 respectively; header baselines are not AttributeList interiors. |
| Same: mixed member/accessor/local-function baseline inventory | 1 | Reviewed member/container walkers; remaining #92/#145–#149/#132. Split by distinct ownership claims on review, not by every host permutation. |
| Same: replacement after containing-entry movement | 1 | ParameterList replacement context and list offsets; remaining parameter #32. Reuse walker bookkeeping, no traversal redesign. |

### Focused consolidation diff

- Remove skipped `LayoutTests.No_diagnostic_for_unattributed_enum_interior`: the old absence-of-support expectation is superseded by reviewed EnumDeclaration `LayoutTests.Fix_authored_multiline_body_chops_without_collapsing_or_adding_trailing_comma`. This is not an AttributeList preservation requirement.
- Remove skipped `LayoutTests.Fix_multiline_struct_separates_attribute_and_formats_supported_descendant`: StructDeclaration `HostTests.Fix_section_expansion_splits_whole_attribute_sequence_without_expanding_lists` owns exterior separation; MethodDeclaration `HostTests.Fix_preformatted_multiline_body_moves_intact_and_separates_attributes` owns body placement; Block `LayoutTests.Fix_direct_statements_sharing_brace_and_statement_lines` owns block expansion. Do not reproduce their combined child transformations in a list fixture.
- Remove skipped `WidthTests.No_diagnostic_for_utf16_suffix_at_exact_limit` in favor of the delivered shared exact/over-limit helper. Preserve the distinct suffix-selection claim in active ClassDeclaration `WidthTests.Fix_attribute_exterior_width_includes_trailing_comment`, moved from AttributeList with unchanged source/output except diagnostic markup. The closing marker belongs after the class closer, before the trailing comment. This targeted correction passes without production changes; it is not blanket skip re-enablement or a new UTF-16 helper test.
- Remove the two initially proposed Layout additions after human review identified existing coverage. Host/target/nonzero-baseline combinations alone did not establish a distinct missing operation. `AttributeList/LayoutTests.cs` has no net change from the baseline. The two Ownership removals above were accepted by the human; the revised actual class-test/accounting diff remains the test-review checkpoint. No production/shared-helper/rewriter change is proposed, and no retained prose requirement is retired before human review.

### Indirect ownership review

Current migrated host extensions use shared AttributeHost operations for **exterior** sequence decisions. Ordinary `VisitAttributeList` uses `VisitTwice` and the list extension, then ordinary descendant visitors; the extension's normalization uses shared boundary trivia/comma joining without formatting target/name/argument interiors.

Legacy property/accessor/event/event-field/destructor/operator/conversion/parameter/type-parameter/lambda paths still use `VisitAttributeHost` → `ReformatAttributeHost` → `NormalizeAttributeHost` → direct list `Reformat`, plus `VisitAttributeHostChildren` → `VisitDeclarationChild`. `ReformatLegacyAttributeList` still performs parent-context width policy, and `_deferAttributeWidth` still schedules legacy containing-list work. LocalFunction #132 and ExtensionBlock #131 reach that machinery through their child paths. These are explicit remaining ownership work with the named hosts, **not** an approved architecture exception or a reason to transplant the pipeline into another parent extension. Delegate's separate parent-selected parameter execution remains #359. This checkpoint changes none of those paths and establishes no global dependency chain. Manual source review is not an automated ownership gate; #258 is not installed.

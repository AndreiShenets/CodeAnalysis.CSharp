---
name: formatter-workflow
description: Use when discussing formatter behavior, migrating a syntax kind, implementing a formatting feature, or resuming formatter test or implementation review in this repository.
---

# Formatter workflow

Test preparation before implementation is the default; follow an explicit human instruction to change the sequence. For an untracked behavior question, start at step 2 without creating delivery work merely to answer it.

## 1. Select the next unfinished step

Inspect the issue, dependencies, diff, and review history, including prior threads referenced by the human. Recover approved behavior and architectural decisions before proposing replacements. Identify the selected host/interaction scope and last human-reviewed commit; distinguish this delivery from the kind's eventual all-host contract. Reassess old readiness labels and deliverables against this workflow before relying on them.

- **Migration:** use one ticket per syntax kind. Compare existing extensions, rewriter coordination, helpers, tests, and specs. Reuse implemented logic; identify ownership violations and distinguish restructuring from behavioral corrections.
- **New behavior:** update the existing issue where available. Find analogous helpers/tests and identify actual behavioral differences.
- **Scope discipline:** keep implementation and tests within the selected syntax kinds and explicitly agreed interactions. Related kinds are references, not automatic additions to the delivery; appearing as a direct child or offering an analogous example does not put their internal formatting in scope. Keep other-kind work with its owning task. Agree any necessary scope expansion before editing, and include the selected scope in delegated briefs. At test and implementation review, account for every changed syntax kind against that scope.

Use native child issues/dependencies when separate steps help; ask about the breakdown only when a scope decision is needed. Follow tracker selection/claim rules for new work; an existing assignment alone does not prevent resuming explicitly requested work. Continue factual investigation and authorized work automatically; pause for unresolved decisions, human diff review, or blockers.

**Proceed when:** entry path, scope, current review checkpoint, reusable code/tests, and known ownership gaps are identified; scope questions blocking the next step are resolved.

## 2. Settle expected behavior

Read `docs/agents/formatter-common-rules.md`. Before syntax-specific grilling, map the kind to agreed patterns in that guidance and reviewed tests. Compare structural roles, triggers, accepted layouts, indentation, joining, width order, preservation, and ownership rather than visual similarity alone.

Present a compact mapping with source references, representative complete Before/After examples, and kind-specific differences. Treat direct applications of agreed patterns as pre-agreed defaults: state the inherited rules and proceed without reconfirming each one. Use `grilling` only for new patterns, ambiguous mappings, conflicting requirements, or proposed exceptions; group related differences into one pattern-level decision. Distinguish current-kind output from composed output. Use `domain-modeling` for terminology/glossary work.

Keep temporary decisions/open questions in the issue when tracked. Reconcile existing specs, tests, and output under `docs/specs/structural-honesty/index.md#sources-and-status`: reviewed tests replace requirements only for the migrated scope. Account for every existing requirement before retirement; unmigrated requirements remain in force.

During discussion and review, propose uncertain generalizations to the human. Record agreed cross-cutting defaults immediately in `docs/agents/formatter-common-rules.md`; keep syntax-specific triggers, boundaries, offsets, mappings, and exceptions in the owning behavioral contracts. Detailed cases belong in reviewed tests. During migration, preserve each retiring requirement in its appropriate durable home.

**Proceed when:** expected outputs for the selected scope are agreed; deferred behavior has explicit scope and linked work.

## 3. Prepare the test diff

Retain useful cases, consolidate duplicates, explicitly correct wrong expectations, and fill gaps. Add a regression case when a concrete failure exposes missing coverage. For shared-pattern review corrections, audit every selected kind and analogous fixture; surface genuine contract conflicts before retaining a different expectation.

Co-locate migrated syntax-kind tests under `tests/CodeAnalysis.CSharp.Tests/SyntaxKinds/<Kind>/`. Keep structural-baseline unit tests in `WalkerTests.cs` beside the formatter Verify files; walker tests remain outside TestArea validation.

- Group cases by their main behavioral claim in `LayoutTests.cs`, `WidthTests.cs`, `TriviaTests.cs`, and optional `HostTests.cs`. Create only applicable, populated categories: a kind without width triggers needs no width suite. Keep related no-diagnostic and fix cases together. Width-boundary cases belong under Width even when they configure a setting; avoid chronological catch-alls.
- Keep complete literal fixtures, separate parameterless cases, and existing analyzer/code-fix/configuration helpers. Raw strings carry real line breaks/indentation; escaped strings are for exact EOL bytes. Use the standard analyzer/fixer Verify flow for syntax-kind behavior and ordinary unit tests for shared utilities.
- **Structure-first coverage:** derive cases from SyntaxTree roles, owned boundaries, and layout-relevant trivia; assert the target visual layout. Extend an existing fixture when it can establish another claim; a distinct assertion alone does not justify a new test. Keep a separate case when combining would hide an independent trigger, ownership interaction, or preservation requirement. Different visuals, entry types, omitted sections, or internal paths alone do not justify duplicates. Use representative hosts for common behavior and host variants for distinct ownership or integration claims. Child expansion triggering parent layout belongs with parent-trigger cases.
- Keep child interiors preformatted and single-line unless their multiline shape establishes the tested trigger, spacing, or preservation claim. For blank-line insertion, start with missing gaps so the expected output proves insertion. Include composed child-formatting changes only for an explicitly selected interaction whose child behavior is already supported or included in the agreed delivery scope.
- Test configuration binding/fallback and generic EOL, indentation-size, and tab/space rendering in the existing binder and shared-utility suites. Syntax-kind tests cover distinct layout decisions and ownership; changing a setting alone does not justify another case or a configuration category. Use a nondefault setting only when needed to expose a distinct kind-specific claim, and group that case by its behavioral claim.
- First check whether typed `[TestArea]` and its validation are integrated; the accepted prototype alone does not install them. If absent, link the integration prerequisite rather than inventing another schema. When available, use normalized identity/effective-settings validation and `NoAction` for unchanged cases. Investigate collisions instead of adding arbitrary distinguishing tags or automatically deleting cases.
- Cover distinct owner-level decisions and ownership boundaries through existing Verify fixtures. Reuse shared-helper coverage for generic trivia mechanics; another trivia type, child-interior variant, or subgroup combination alone does not justify another syntax-kind case. Add direct-operation coverage only for a concrete claim the existing tests cannot establish, subject to human test review. Verify that every applicable active Verify test is discovered by metadata checks; utility unit tests remain outside TestArea. Resolve inadequate metadata vocabulary during test review rather than silently exempting cases.
- Class- and method-skipped cases are excluded from metadata checks, but remain accounted for in migration. Deferred host cases need a linked task and re-enabling condition. Generic mechanics belong in active shared-helper coverage: verify existing coverage or prepare the missing helper case for review, then remove the syntax-kind duplicate rather than parking it as skipped. Report actual checks and pending failures/skips, not skipped cases as passing coverage.

**Pause for human review of the actual test diff.** Prepared tests are not approved tests. Approved, committed tests identify the resumable checkpoint; respect no-commit instructions. Continue when implementation is authorized by the human's request. An unmerged tests PR or open dependency ticket does not block an explicit implementation request.

After approval, account for requirements in reviewed tests, common guidance, or explicit linked unresolved work, then **delete the migrated syntax kind's spec file**. Replace its index entry and incoming links with the executable contract or the owning unresolved task. Preserve requirements needed by unmigrated kinds in their own contracts/tasks; cross-kind references are not a reason to retain the migrated spec. Do not replace deletion with a status banner, shortened spec, or relocated copy. Record the approved commit. Implementation then follows that contract; newly exposed expectation gaps return to test review.

## 4. Implement the reviewed scope

Read `docs/agents/formatter-architecture.md`. Check the intended visitor/extension call sequence against recovered architectural decisions before editing, and the complete resulting sequence before reporting completion. Reuse existing operations and enforce ownership through indirect helper calls as well as direct ones. Missing child formatting is a dependency, not permission to absorb its interiors into the parent.

If implementation exposes a need for new or changed tests, return to step 3 and obtain review before continuing the implementation that depends on them. This includes helper and ownership tests. Apply the same checkpoint when delegating: an implementation brief must not authorize unreviewed test additions.

Discover which metadata and architecture checks are integrated and which gates the human requires for this delivery. Report missing required checks as linked prerequisites; respect explicit decisions to use manual review or defer enforcement. Run available behavior, metadata, and architecture checks separately, including affected helpers/migrated consumers. Verify required fix stability and compilation through existing helpers; use their fix-iteration configuration for one-fix requirements. Remove completed-scope blanket skips; deferred cases need specific linked reasons. Fix failing agreed requirements rather than weakening checks.

Before implementation handoff, verify that the migrated spec is deleted and its incoming links resolve to the approved tests, common guidance, or owning unresolved tasks.

**Pause for human review of the actual implementation diff and check results, separately from test review.** New behavior questions return to step 2; changed expectations return to test review.

## 5. Deliver or hand off

Use normal Git/PR delivery and human-controlled merge, without a separate approval protocol. For continuation across sessions, identify the current step, reviewed commit/PR, checks, unresolved decisions, and next action in the existing issue/PR when needed. Reconcile tracking with actual delivery.

Before handoff, capture agreed formatting rules still present only in the conversation: cross-cutting defaults in the common-rule document, syntax-specific rules in their owning behavioral contracts.

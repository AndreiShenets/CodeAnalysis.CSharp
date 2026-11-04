---
name: formatter-workflow
description: Use when discussing formatter behavior, migrating a syntax-class formatter, implementing a formatting feature, or resuming formatter test or implementation review in this repository.
---

# Formatter workflow

Test preparation before implementation is the default; follow an explicit human instruction to change the sequence. For an untracked behavior question, start at step 2 without creating delivery work merely to answer it.

## 1. Select the next unfinished step

Inspect the issue, dependencies, diff, and review history, including prior threads referenced by the human. Recover approved behavior and architectural decisions before proposing replacements. Identify the selected host/interaction scope and last human-reviewed commit; distinguish this delivery from the kind's eventual all-host contract. Reassess old readiness labels and deliverables against this workflow before relying on them.

- **Migration:** group delivery by concrete Roslyn syntax class under [syntax-class grouping](references/architecture.md#implementation-shape). Inventory all represented kinds and their supported, deferred, or unsupported scope. Coordinate existing per-kind tickets rather than creating duplicate issues. Compare existing extensions, rewriter coordination, helpers, tests, and specs. Reuse implemented logic; identify ownership violations and distinguish restructuring from behavioral corrections.
- **New behavior:** update the existing issue where available. Find analogous helpers/tests and identify actual behavioral differences.
- **Current-syntax scope:** work only at the selected concrete syntax class's level: its own tokens/trivia and immediate-child placement, including direct list-entry starts. Child interiors belong exclusively to their own syntax-class tickets, extensions and test suites. Existing child support, historical composition fixtures and parent reconciliation requirements do not expand this scope. Include the selected class/kinds/hosts in delegated briefs; at both diff reviews, identify the owning syntax and boundary for every changed region.
- **Child prerequisites:** only verify that the required child extension is already implemented or that an owning ticket exists; create/link a missing ticket through the issue tracker. A child-interior requirement discovered here goes to that ticket, not into this delivery's implementation or tests. If missing child support concretely blocks a parent case, record the dependency or defer that case while continuing independent current-syntax work; do not impose a blanket child-first migration chain.

Use native child issues/dependencies when separate steps help; ask about the breakdown only when a scope decision is needed. Follow tracker selection/claim rules for new work; an existing assignment alone does not prevent resuming explicitly requested work. Continue factual investigation and authorized work automatically; pause for unresolved decisions, human diff review, or blockers.

A parent issue must encompass the child's deliverable. Discovering work during an audit does not by itself establish that parent relationship.

**Proceed when:** entry path, scope, current review checkpoint, reusable code/tests, and known ownership gaps are identified; scope questions blocking the next step are resolved.

## 2. Settle expected behavior

Read the [common rules](references/common-rules.md). Before syntax-specific grilling, derive syntax applicability, thresholds, and exceptions from reviewed tests; use the owning issue for decisions awaiting test approval. Map the syntax class and its represented kinds to agreed patterns by comparing structural roles, triggers, accepted layouts, indentation, joining, width order, preservation, and ownership rather than visual similarity alone.

Present a compact mapping with source references, representative complete Before/After examples, and kind-specific differences. Treat direct applications of agreed patterns as pre-agreed defaults: state the inherited rules and proceed without reconfirming each one. Use `grilling` only for new patterns, ambiguous mappings, conflicting requirements, or proposed exceptions; group related differences into one pattern-level decision. Distinguish current-kind output from composed output. Use `domain-modeling` for terminology/glossary work.

Keep temporary decisions/open questions in the issue when tracked. Reconcile existing specs, tests, and output: reviewed tests replace requirements only for the migrated scope. Account for every existing requirement before retirement; unmigrated requirements remain in force.

During discussion and review, propose uncertain generalizations to the human. Record agreed syntax-neutral patterns in the [common rules](references/common-rules.md). Keep syntax-specific applicability, thresholds, exceptions, and detailed outcomes in reviewed tests, with decisions awaiting test approval in the owning issue. Implementation explains how the rules work; it does not establish intended behavior. During migration, preserve each retiring requirement in its appropriate durable home.

**Proceed when:** expected outputs for the selected scope are agreed; deferred behavior has explicit scope and linked work.

## 3. Prepare the test diff

Retain useful cases, consolidate duplicates, explicitly correct wrong expectations, and fill gaps. Add a regression case when a concrete failure exposes missing coverage. For shared-pattern review corrections, audit every selected kind and analogous fixture; surface genuine contract conflicts before retaining a different expectation.

Co-locate migrated formatter tests under `tests/CodeAnalysis.CSharp.Tests/Syntax/<SyntaxClass>/`, using the concrete class name without its `Syntax` suffix (`RecordDeclarationSyntax` → `RecordDeclaration`). Keep structural-baseline unit tests in `WalkerTests.cs` beside the formatter Verify files; walker tests remain outside TestArea validation.

- Group cases by their main behavioral claim in `LayoutTests.cs`, `WidthTests.cs`, and optional `HostTests.cs`. Create only applicable, populated categories: a group without width triggers needs no width suite. A separate `TriviaTests.cs` requires syntax-specific trivia behavior beyond covered shared mechanics; trivia appearing in a fixture is not sufficient. Keep related no-diagnostic and fix cases together. Width-boundary cases belong under Width even when they configure a setting; avoid chronological catch-alls.
- Keep complete literal fixtures, separate parameterless cases, and existing analyzer/code-fix/configuration helpers. Raw strings carry real line breaks/indentation; escaped strings are for exact EOL bytes. Use the standard analyzer/fixer Verify flow for syntax-kind behavior and ordinary unit tests for shared utilities. Verify builders default to one incremental fix and one Fix All iteration; use `WithFixIterations` only for explicit overrides.
- **Structure-first coverage:** derive cases from SyntaxTree roles, owned boundaries, and layout-relevant trivia; assert the target visual layout. Extend an existing fixture when it can establish another claim; a distinct assertion alone does not justify a new test. Keep a separate case when combining would hide an independent trigger, ownership interaction, or preservation requirement. Different visuals, entry types, omitted sections, or internal paths alone do not justify duplicates. Use representative hosts for common behavior and host variants for distinct current-syntax placement or preservation claims.
- **Retirement evidence:** before removing or replacing a historical test, identify its distinct claims and cite surviving coverage or an approved reason each claim is obsolete. For known integration regressions, surviving coverage must exercise the same interaction; similar output or shared mechanics alone do not establish duplication. Include this accounting with the test diff.
- **Child preservation:** keep child interiors preformatted and unchanged between Before and After. Use single-line children unless an already-multiline child establishes the current syntax's trigger, baseline or preservation claim. A method-body placement fixture, for example, moves an already-formatted body intact; block expansion belongs to the Block ticket/suite. Apply the same boundary to child normalization, wrapping and interior reindentation, even when those operations already exist. For blank-line insertion, start with missing owned gaps so the expected output proves insertion.
- Test configuration binding/fallback and generic EOL, indentation-size, and tab/space rendering in the existing binder and shared-utility suites. Syntax-class suites cover distinct layout decisions and ownership; changing a setting alone does not justify another case or a configuration category. Use a nondefault setting only when needed to expose a distinct kind-specific claim, and group that case by its behavioral claim.
- First check whether typed `[TestArea]` and its validation are integrated; the accepted prototype alone does not install them. If absent, link the integration prerequisite rather than inventing another schema. When available, use normalized identity/effective-settings validation and `NoAction` for unchanged cases. Investigate collisions instead of adding arbitrary distinguishing tags or automatically deleting cases.
- **Shared-trivia reuse:** owning tokens/trivia defines the edit boundary, not a requirement to retest mechanics already covered by SyntaxTrivia/shared-helper tests. Inspect existing coverage first; reuse it for comment preservation/ownership, directives and disabled text, guarded joining, gap removal and trivia rendering. Syntax-class Verify fixtures prove a distinct choice of boundary, trigger or baseline, using representative trivia only when needed to expose that decision. Do not replay shared trivia cases per syntax class or per owned boundary. Apply **Structure-first coverage** to remaining claims; fill shared-coverage gaps at the shared seam, not in consumer suites.
- Add direct-operation coverage only for a concrete claim the existing tests cannot establish, subject to human test review. Verify that every applicable active Verify test is discovered by metadata checks; utility unit tests remain outside TestArea. Resolve inadequate metadata vocabulary during test review rather than silently exempting cases.
- **Skip evidence:** before retaining a skipped case as blocked, probe it against the current branch. Distinguish output mismatches, diagnostic-marker mismatches, implementation exceptions, and fix-stability failures. If a probe cannot run, record the missing prerequisite rather than claim a demonstrated defect. Account for skipped or deferred coverage with linked work and a re-enabling condition. Report passing, failing, and skipped coverage separately.

**Pause for human review of the actual test diff.** Prepared tests are not approved tests. Approved, committed tests identify the resumable checkpoint; respect no-commit instructions. Continue when implementation is authorized by the human's request. An unmerged tests PR or open dependency ticket does not block an explicit implementation request.

After approval, record the approved commit and **delete the migrated kinds' spec files**. Approved tests are the executable contract for their reviewed scope; completed migration leaves no specs for its migrated kinds. Implementation follows that contract; newly exposed expectation gaps return to test review.

## 4. Implement the reviewed scope

Read the [architecture reference](references/architecture.md). Check the intended visitor/extension call sequence against recovered architectural decisions before editing, and the complete resulting sequence before reporting completion. Reuse existing operations and enforce ownership through indirect helper calls as well as direct ones. Missing child formatting is a dependency, not permission to absorb its interiors into the parent.

If implementation exposes a need for new or changed tests, return to step 3 and obtain review before continuing the implementation that depends on them. This includes helper and ownership tests. Apply the same checkpoint when delegating: an implementation brief must not authorize unreviewed test additions.

Discover which metadata and architecture checks are integrated and which gates the human requires for this delivery. Report missing required checks as linked prerequisites; respect explicit decisions to use manual review or defer enforcement. Run available behavior, metadata, and architecture checks separately, including affected helpers/migrated consumers. Verify required fix stability and compilation through existing helpers; use their fix-iteration configuration for one-fix requirements. Remove completed-scope blanket skips; deferred cases need specific linked reasons. Fix failing agreed requirements rather than weakening checks.

**Pause for human review of the actual implementation diff and check results, separately from test review.** New behavior questions return to step 2; changed expectations return to test review.

## 5. Deliver or hand off

Use normal Git/PR delivery and human-controlled merge, without a separate approval protocol. For continuation across sessions, identify the current step, reviewed commit/PR, checks, unresolved decisions, and next action in the existing issue/PR when needed. Reconcile tracking with actual delivery.

Before declaring completion, account for every in-scope requirement and historical claim with delivery evidence, surviving coverage, approved retirement, or a concrete unresolved blocker. Report remaining blocked scope as unfinished. Uninvestigated in-scope claims remain unfinished work; moving them to a follow-up does not complete their investigation.

Before handoff, capture agreed formatting rules still present only in the conversation: cross-cutting defaults in the common-rule document, syntax-specific rules in their owning behavioral contracts.

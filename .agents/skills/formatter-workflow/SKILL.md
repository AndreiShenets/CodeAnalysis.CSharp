---
name: formatter-workflow
description: Use when discussing formatter behavior, migrating a syntax-class formatter, implementing a formatting feature, or resuming formatter test or implementation review in this repository.
---

# Formatter workflow

Prepare tests before implementation unless the human explicitly changes the sequence. For an untracked behavior question, start at step 2; answering it needs no delivery ticket.

A **rule change** is any new or changed trigger, threshold, exception, baseline, or term, whatever its source: a human answer, a review comment, or a failing test. A rule change at any step re-enters step 2.

## 1. Select the next unfinished step

Read the issue, dependencies, diff, review history, and human-referenced threads. Recover approved behavior and architecture before proposing changes. Identify this delivery's hosts/interactions and last human-reviewed commit, separately from the eventual all-host contract. Recheck old readiness labels and deliverables against this workflow.

- **Migration:** use [syntax-class grouping](references/architecture.md#implementation-shape). Inventory every represented kind's supported, deferred, or unsupported scope. Coordinate existing per-kind tickets rather than duplicate them. Compare extensions, rewriter coordination, helpers, tests, and specs; reuse implemented logic. Identify ownership violations; separate restructuring from behavior corrections.
- **New behavior:** reuse the existing issue where possible. Find analogous helpers/tests and identify the behavior differences.
- **Current-syntax scope:** change only the selected class's tokens/trivia and immediate-child placement, including direct list-entry starts. Child interiors belong to their own tickets, extensions, and suites. Existing child support, historical composition fixtures, and parent reconciliation do not expand this scope. Include class/kinds/hosts in delegated briefs. At both diff reviews, identify each changed region's owning syntax and boundary.
- **Child prerequisites:** only verify that required child support exists or has an owning ticket; create/link a missing ticket. Put discovered child-interior requirements there, not in this delivery's implementation or tests. If missing support blocks a parent case, record the dependency or defer that case and continue independent work. Avoid blanket child-first migration chains.

Use native child issues/dependencies when useful; ask about breakdowns only for scope decisions. Follow tracker selection/claim rules for new work; an existing assignment does not prevent an explicitly requested resumption. Continue investigation and authorized work; pause for unresolved decisions, human diff review, or blockers.

A parent issue must encompass the child's deliverable; discovery during its audit does not establish parenthood.

**Proceed when:** entry path, scope, reviewed checkpoint, reusable code/tests, and ownership gaps are identified, with blocking scope questions resolved.

## 2. Settle expected behavior

Load `domain-modeling` on entry and keep it active through delivery; skip its ADRs. Challenge every proposed term, trigger, threshold, and exception against `GLOSSARY.md` and common rules.

Read the [common rules](references/common-rules.md). Derive applicability, thresholds, and exceptions from reviewed tests before syntax-specific grilling; pending decisions belong in the owning issue. Map the class and its kinds to agreed patterns by roles, triggers, layouts, indentation, joining, width order, preservation, and ownership—not visual similarity alone.

Present a compact mapping with sources, complete representative Before/After examples, and kind-specific differences. State inherited rules and proceed without reconfirming direct applications. Use `grilling` only for new patterns, ambiguous mappings, conflicts, or exceptions; group related differences into one pattern-level decision. Distinguish current-kind output from composed output.

Keep temporary decisions/open questions in the tracked issue. Ask the human about uncertain generalizations. Record agreed syntax-neutral patterns in common rules; syntax-specific applicability, thresholds, exceptions, and outcomes belong in reviewed tests. Pending test approval, keep those decisions in the owning issue. Implementation explains mechanics, not intended behavior.

Reconcile specs, tests, and output before retiring requirements. Reviewed tests replace specs only for their migrated scope. Give every retiring requirement a durable home; unmigrated requirements remain in force.

**Proceed when:** selected outputs are agreed; deferred behavior has explicit scope and linked work; every new or changed term and syntax-neutral pattern is reflected in `GLOSSARY.md` and common rules.

## 3. Prepare the test diff

Retain useful cases, consolidate duplicates, correct wrong expectations explicitly, and fill gaps. Add regressions for concrete failures that expose missing coverage. For shared-pattern review corrections, audit every selected kind and analogous fixture; surface contract conflicts before retaining different expectations.

### Organization and fixtures

- Put migrated tests in `tests/CodeAnalysis.CSharp.Tests/Syntax/<SyntaxClass>/`, dropping the `Syntax` suffix (`RecordDeclarationSyntax` → `RecordDeclaration`). Keep structural-baseline unit tests alongside Verify files in `WalkerTests.cs`, outside TestArea validation.
- Group by behavioral claim: `LayoutTests.cs`, `WidthTests.cs`, and optional `HostTests.cs`. Create only populated, applicable categories. `TriviaTests.cs` requires syntax-specific behavior beyond shared mechanics, not merely trivia in fixtures. Keep related no-diagnostic/fix cases together. Width boundaries belong under Width even when settings expose them; avoid chronological catch-alls.
- Use complete literal fixtures, separate parameterless cases, and existing analyzer/fixer/configuration helpers. Raw strings hold real line breaks/indentation; escaped strings test exact EOL bytes. Use Verify for syntax-kind behavior and unit tests for shared utilities. Defaults are one incremental fix and one Fix All iteration; use `WithFixIterations` only for explicit overrides.

### Coverage and reuse

- **Structure-first coverage:** derive cases from SyntaxTree roles, owned boundaries, and layout-relevant trivia; assert visual layout. Extend existing fixtures where useful. An extra assertion alone needs no new test; separate cases when combining would hide an independent trigger, ownership interaction, or preservation requirement. Different visuals, entry types, omitted sections, or internal paths alone do not justify duplicates. Use representative hosts; add variants for distinct current-syntax placement or preservation.
- **Retirement evidence:** before removing/replacing a historical test, identify its distinct claims and cite surviving coverage or an approved reason each is obsolete. Integration coverage must exercise the same interaction; similar output or shared mechanics does not prove duplication. Include this accounting with the diff.
- **Child preservation:** keep child interiors preformatted and unchanged between Before and After. Use single-line children unless existing multiline layout proves the current syntax's trigger, baseline, or preservation claim. Move a preformatted method body intact; Block owns its expansion. The same boundary covers child normalization, wrapping, and interior reindentation, even if implemented. To prove blank-line insertion, omit the required owned gaps from the input.
- **Settings reuse:** binder/shared-utility suites own binding, fallback, and generic EOL/indent-size/tab/space rendering. Syntax suites prove distinct layout or ownership. A setting change alone needs no new case/category; use nondefaults only to expose distinct kind-specific claims, grouped by behavior.
- **Shared-trivia reuse:** inspect SyntaxTrivia/shared-helper coverage for comment preservation/ownership, directives/disabled text, guarded joins, gap removal, and rendering. Owned boundaries do not require replaying these mechanics per class or boundary. Syntax Verify cases prove distinct boundary, trigger, or baseline decisions; use representative trivia only to expose them. Apply structure-first coverage to remaining claims; fill shared gaps at the shared seam.
- Add direct-operation tests only for concrete claims existing tests cannot establish, subject to human test review.

### Validation and deferrals

- Check that typed `[TestArea]` and validation are integrated; prototype acceptance is not integration. If absent, link that prerequisite rather than invent a schema. Use normalized identity/effective-settings validation and `NoAction` for unchanged cases. Investigate collisions; arbitrary tags or automatic deletions are not remedies.
- Metadata checks must discover every applicable active Verify test; utility unit tests stay outside TestArea. Resolve vocabulary gaps during test review rather than exempt cases.
- **Skip evidence:** before retaining a case as blocked, probe it on the current branch. Separate output mismatches, diagnostic-marker mismatches, implementation exceptions, and fix-stability failures. If a probe cannot run, name the prerequisite rather than claim a demonstrated defect. Link deferred/skipped work and its re-enabling condition. Report passing, failing, and skipped coverage separately.

**Pause for human review of the actual test diff.** Prepared is not approved. Approved, committed tests mark the resumable checkpoint; respect no-commit instructions. Continue when the human authorizes implementation, even if the tests PR is unmerged or a dependency ticket is open.

After approval, record the commit and **delete the migrated kinds' spec files**. Approved tests are the contract for reviewed scope; completed migration leaves no specs for migrated kinds. New expectation gaps return to test review.

## 4. Implement the reviewed scope

Read the [architecture reference](references/architecture.md). Check the visitor/extension call sequence against approved decisions before editing and again before reporting completion, including indirect helper calls. Reuse existing operations. Missing child formatting remains a dependency, not parent-owned work.

New or changed tests—including helper/ownership tests—return to step 3 for human review before dependent implementation continues. Delegated implementation briefs must preserve this checkpoint.

Identify integrated metadata/architecture checks and human-required gates. Link missing required checks as prerequisites; respect manual-review or enforcement-deferral decisions. Run available behavior, metadata, and architecture checks separately, covering affected helpers/migrated consumers. Use existing helpers for compilation and required fix stability, including one-fix iteration settings. Remove completed-scope blanket skips; give deferred cases specific linked reasons. Fix agreed requirements rather than weaken checks.

**Pause for human review of the actual implementation diff and check results, separately from test review.** Behavior questions and rule changes return to step 2; changed expectations return to test review.

## 5. Deliver or hand off

Use normal Git/PR delivery and human-controlled merge, without another approval protocol. For cross-session handoff, record the current step, reviewed commit/PR, checks, open decisions, and next action in the existing issue/PR as needed. Align tracking with delivery.

Before reporting completion, account for every in-scope requirement and historical claim: delivery evidence, surviving coverage, approved retirement, or a concrete blocker. Blocked or uninvestigated scope is unfinished; a follow-up ticket does not complete its investigation.

Before reporting completion or handoff, preserve conversation-only agreements: shared defaults in common rules, terms in `GLOSSARY.md`, syntax-specific rules in their owning behavioral contracts. Done when all three match the delivered behavior.

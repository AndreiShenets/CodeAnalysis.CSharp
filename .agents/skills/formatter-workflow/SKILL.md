---
name: formatter-workflow
description: Use when discussing formatter behavior, adding or changing a syntax-class formatter, or resuming formatter test or implementation review in this repository.
---

# Formatter workflow

Reviewed tests are the behavioral contract. [Common rules](references/common-rules.md) hold only syntax-neutral defaults; `GLOSSARY.md` holds terms. Prepare tests before implementation unless the human explicitly changes the sequence. For an untracked behavior question, start at step 2; it needs no delivery ticket.

A **rule change** is any new or changed trigger, threshold, exception, baseline, or term, whatever its source: a human answer, a review comment, or a failing test. A rule change at any step re-enters step 2.

A **defect class** is the root shape behind a found defect, such as a parent deciding from a child's current span instead of its prediction. Handle every defect as its class, whatever its source (an audit, a review comment, a failing test): name the shape, find every site with it in `src/`, and probe each with a minimal input. Each site that reproduces gets a regression in step 3 and a fix in step 4 of the same delivery; each site that does not stays unchanged and is listed in the PR as probed clean. The class is done when every site is accounted for.

## 1. Select the next unfinished step

Read the issue, dependencies, diff, review history, and human-referenced threads. Recover approved behavior and architecture before proposing changes. Identify this delivery's hosts/interactions and the last human-reviewed commit.

- **Scope:** use [syntax-class grouping](references/architecture.md#implementation-shape). Change only the selected class's tokens/trivia and immediate-child placement, including direct list-entry starts. Child interiors belong to their own owners, formatters, and suites; existing child support or composition fixtures do not expand this scope. Include class/kinds/hosts in delegated briefs. At both diff reviews, identify each changed region's owning syntax and boundary.
- **Reuse:** find analogous formatters, shared helpers, and tests; reuse implemented logic and identify the behavior differences. Separate restructuring from behavior corrections.
- **Child prerequisites:** verify that required child support exists or has an owning ticket; create/link a missing one and put child-interior requirements there. If missing support blocks a parent case, defer that case with a linked dependency and continue independent work.

Reuse existing issues; use native child issues/dependencies where useful. A parent issue must encompass the child's deliverable; discovery during its audit does not establish parenthood. Follow tracker selection/claim rules for new work; an existing assignment does not block an explicitly requested resumption. Pause only for unresolved decisions, human diff review, or blockers.

**Proceed when:** scope, reviewed checkpoint, reusable code/tests, and ownership gaps are identified, with blocking scope questions resolved.

## 2. Settle expected behavior

Load `domain-modeling` and keep it active through delivery; skip its ADRs. Challenge every proposed term, trigger, threshold, and exception against `GLOSSARY.md` and common rules.

Read the [common rules](references/common-rules.md). Derive applicability, thresholds, and exceptions from reviewed tests first. Map the class and its kinds to agreed patterns by roles, triggers, layouts, indentation, joining, width order, preservation, and ownership, not visual similarity alone.

Present a compact mapping with sources, complete representative Before/After examples, and kind-specific differences. State inherited rules and proceed without reconfirming direct applications. Use `grilling` only for new patterns, ambiguous mappings, conflicts, or exceptions; group related differences into one pattern-level decision. Distinguish current-kind output from composed output.

Record decisions where they live:

- Syntax-neutral patterns → common rules, after human approval of the generalization.
- Terms → `GLOSSARY.md`.
- Syntax-specific applicability, thresholds, exceptions, and outcomes → reviewed tests; until test approval, the owning issue.
- Implementation comments explain mechanics, not intended behavior.

**Proceed when:** selected outputs are agreed, deferred behavior has explicit scope and linked work, and every new or changed term and pattern is recorded.

## 3. Prepare the test diff

Retain useful cases, consolidate duplicates, correct wrong expectations explicitly, and fill gaps. Add regressions for concrete failures that expose missing coverage. For shared-pattern corrections, audit every selected kind and analogous fixture; surface contract conflicts before retaining different expectations.

### Organization and fixtures

- Put tests in `tests/CodeAnalysis.CSharp.Tests/Syntax/<SyntaxClass>/`, dropping the `Syntax` suffix (`RecordDeclarationSyntax` → `RecordDeclaration`). Keep structural-baseline unit tests (verifying `FormatContext.GetBaseline` / `GetChildBaseline`) in the class folder, outside TestArea validation.
- Group by behavioral claim: `LayoutTests.cs`, `WidthTests.cs`, optional `HostTests.cs`. Create only populated categories. `TriviaTests.cs` requires syntax-specific trivia behavior beyond shared mechanics. Width boundaries belong under Width even when settings expose them.
- Use complete literal fixtures, separate parameterless cases, and existing analyzer/fixer/configuration helpers. Use Verify for syntax-kind behavior and unit tests for shared utilities. Defaults are one incremental fix and one Fix All iteration; use `WithFixIterations` only for explicit overrides.
- Every Verify test carries a typed `[TestArea]`; use `NoAction` for unchanged cases. Investigate metadata collisions rather than add arbitrary tags or delete cases.
- A metadata collision first means the tests likely make the same claim: merge them into one fixture. `ExplicitUniqueAttribute` is forbidden without a collision, and allowed only when the colliding tests make different behavioral claims the typed dimensions cannot express; its text names that difference. A variant that recurs across suites gets a typed dimension instead.

### Coverage

- **Structure-first:** derive cases from SyntaxTree roles, owned boundaries, and layout-relevant trivia; assert visual layout. Extend existing fixtures where an extra assertion suffices. Add a separate case only for an independent trigger, ownership interaction, or preservation requirement; different visuals, entry types, or internal paths alone do not justify one. Use representative hosts; add variants only for distinct current-syntax placement or preservation.
- **Child preservation:** keep child interiors preformatted and unchanged between Before and After. Use single-line children unless multiline layout proves the current syntax's trigger, baseline, or preservation claim. A preformatted method body moves intact; Block owns its expansion. To prove blank-line insertion, omit the required gaps from the input.
- **Shared seams:** settings binding/fallback, EOL and tab/space rendering, inline-spacing mechanics, comment/directive preservation, guarded joins, and gap removal are covered once in shared-helper suites. Syntax suites prove only their distinct boundary, trigger, or baseline decisions, using representative trivia or nondefault settings only to expose them. Fill shared gaps at the shared seam.
- **Retirement evidence:** before removing or replacing a test, name its distinct claims and cite surviving coverage or an approved reason each is obsolete. Similar output or shared mechanics does not prove duplication.
- Add direct-operation tests only for claims Verify tests cannot establish.

### Skips

Before retaining a case as blocked, probe it on the current branch. Separate output mismatches, diagnostic-marker mismatches, exceptions, and fix-stability failures; if a probe cannot run, name the prerequisite. Link each skip's work and re-enabling condition. Report passing, failing, and skipped coverage separately.

**Pause for human review of the actual test diff.** Prepared is not approved. Approved, committed tests mark the resumable checkpoint; respect no-commit instructions. Continue when the human authorizes implementation, even if the tests PR is unmerged or a dependency ticket is open. New expectation gaps return to test review.

## 4. Implement the reviewed scope

Read the [architecture reference](references/architecture.md). Implement or update the class's stateless `SyntaxFormatter<TNode>` singleton, register its supported kinds in `FormatterRegistry`, and reuse `FormatContext` operations and shared syntax-family helpers. Check the formatter's contract methods and helper call sequence against approved ownership and stage order before editing and again before reporting completion. Missing child formatting remains a dependency, not parent-owned work.

Approved expectations are fallible. When one looks off, or reaching it takes machinery beyond the rules (an ad-hoc baseline override, extra state, a special case), stop and ask the human whether the expectation is wrong, showing the output the simple implementation gives. Keep the implementation simple; the expectation is what gets revisited.

New or changed tests, including helper/ownership tests, return to step 3 for human review before dependent implementation continues. Delegated implementation briefs must preserve this checkpoint.

Run behavior, metadata, and `FormatterRegistry` completeness checks, covering affected helpers and consumers, with compilation and fix stability through existing helpers. Remove completed-scope skips; give deferred cases specific linked reasons. Fix agreed requirements rather than weaken checks.

**Pause for human review of the actual implementation diff and check results, separately from test review.** Behavior questions and rule changes return to step 2; changed expectations return to step 3.

## 5. Deliver or hand off

Use normal Git/PR delivery with human-controlled merge. For a cross-session handoff, record the current step, reviewed commit/PR, checks, open decisions, and next action in the existing issue/PR.

**Done when:** every in-scope requirement and retired test claim has delivery evidence, surviving coverage, approved retirement, or a concrete blocker; every site of each found defect class is fixed with a regression or listed as probed clean; and common rules, `GLOSSARY.md`, and reviewed tests match the delivered behavior, including conversation-only agreements. Blocked or uninvestigated scope is unfinished; a follow-up ticket does not complete its investigation.

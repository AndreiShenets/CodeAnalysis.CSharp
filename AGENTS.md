---
applyTo: '**'
---
The file provides common instructions and conventions for agents.

## Background

This solution provides a set of an opinionated C# Analyzers and Formatters for Roslyn .NET Platform.

How things are implemented is extremely important to me. That is why following of already established patterns and conventions is crucial. If you would like to introduce a new approach, it must be well-justified and discussed beforehand. Full test coverage for huge amount of possible syntax formatting cases, their variants and permutations is very important for this project.

## General instruction
- Be concise.
- Follow existing patterns and conventions.
- Keep diffs small; reuse code; avoid new layers unless needed; prefer simple solutions.
- Add concise, intention-focused comments to non-obvious code blocks: explain algorithm choices, invariants/ownership, preservation guarantees, and correctness or performance trade-offs. Explain why, rather than restating obvious operations.
- Use libraries, packages and frameworks already in the solution. No new libraries unless explicit user permission. Ask for permission if needed.
- When asking about or describing formatting behavior, show complete `Before` and `After` code blocks with real line breaks and indentation. Use inline `⏎` notation only for quick questions, never in specs.
- Write multiline test fixtures as raw string literals (`"""`) with real line breaks and indentation, including literal tabs where needed. Use escaped strings when exact line-ending characters are the subject of the test.
- Write `No_diagnostic_`/`No_diagnostics_`, `Fix_`, and `Diagnostic_` cases as separate, parameterless tests with complete literal fixtures. Do not use `[Arguments]` or other data-driven parameterization for these cases.

## Code formatting rules

- Put a multiline assignment value below = and leave a blank line after it.

## Check Report

- For code changes warranting a build or tests, include this report in the final response. Use ❌ in the header if any check failed, ⚪ if none ran.
- Example (use the actual command and scope—solution or test project—and its result):
  **CI Check Report ✅** (Mock MCP API)
  - 🏗️ Build: `dotnet build apps/onv-onix-mock-mcp-api/Onix.MockMcp.slnx` — passed ✅ (or failed ❌ / not run ⚪)
  - 🧪 Tests: `dotnet test apps/onv-onix-mock-mcp-api/Onix.MockMcp.slnx` — `<passed> / <total>` passed ✅ (or failed ❌ / not run ⚪; include counts when available)


## Agent skills

### Workflow defaults

Explicit user instructions override these defaults.

- **Implement / TDD:** Select and briefly state the test seams, following existing test patterns. Treat those seams as pre-agreed and automatically confirmed; proceed without a confirmation prompt. This approval covers seam selection only; other permission requirements still apply.
- **Code review:** Select the starting point automatically when the user supplies none. On a feature branch, use its branch root: the merge-base of `HEAD` and the PR target branch, or the repository's default branch when no PR target is available. On the default branch or detached `HEAD` with uncommitted changes, use `HEAD~1` (the previous commit). State the selected base and resolve it before reviewing; ask only if these rules cannot determine a valid base.
- **Review scope:** With an automatically selected base, review committed changes since that base and any staged, unstaged, and untracked changes. A `<base>...HEAD` diff alone omits uncommitted changes; include `git diff HEAD` and inspect untracked files as well. Check the combined scope before declaring the review empty.
- **Worktrees:** Create worktrees only when explicitly requested by the user. Before using `/implement-spec`'s per-implementer worktrees, obtain permission; invoking the skill alone is not permission to create them.

### Issue tracker

Track implementation work in GitHub Issues using the `gh` CLI. Binding behavior lives in `docs/specs/`. See `docs/agents/issue-tracker.md`.

### Triage labels

Use the canonical labels `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, and `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

Before explaining, implementing, testing, or reviewing formatting behavior, read:

- [GLOSSARY.md](GLOSSARY.md) for agreed domain vocabulary.
- [Sources and Status](docs/specs/structural-honesty/index.md#sources-and-status) for the meaning and authority of the article, specs, legacy Roslynator examples, current tests, and implementation. This section identifies confirmed decisions and explains how to resolve conflicting sources; inherited examples require validation for this iteration.
- The binding spec for a construct is its syntax-kind file under `docs/specs/structural-honesty/syntax/`. Files under `docs/specs/structural-honesty/legacy/` are previous-iteration material: consult them for ideas, never treat them as requirements.

This is a single-context repository with root `GLOSSARY.md` and `docs/adr/`. See [docs/agents/domain.md](docs/agents/domain.md) for the glossary and ADR workflow.

### Formatter implementation

Before discussing or writing formatting specs, or implementing, refactoring, documenting, or reviewing analyzer/code-fix code or formatter tests, read [formatter implementation conventions](docs/agents/formatter-implementation.md).

Before adding formatter tests, read the [test contract](docs/specs/structural-honesty/test-contract.md#boundary-coverage) for coverage scope, including limits on inline-spacing coverage.

### Writing specs

- Write for agents first: prefer compact ownership tables, condition/result rules, and ordered steps where order matters. Keep preconditions, exceptions, indentation baselines, and stopping conditions explicit; concision must preserve precision.
- Specs are prescriptive contracts. Every paragraph must define required behavior, clarify scope or ownership, or provide a necessary example or coverage obligation. Omit speculative rules, generic commentary, and redundant explanations.
- Unimplemented or unspecified syntax is future work, not an exclusion or an unsupported feature. Record it in issues or code TODOs; create a syntax spec only after its behavior is agreed. Reserve exclusion rules for explicit, agreed decisions to exclude behavior, not gaps in implementation or specification.
- State requirements directly: a reader must not need an ADR to discover expected behavior. Give each rule one authoritative home; reference shared and child contracts unless repetition is necessary to make ownership unambiguous. The index provides navigation and authority, not a second copy of the rules.
- Coverage sections inherit the global test matrix and declare applicability plus kind-specific cases and interactions. Preserve coverage obligations without repeating the global permutations.
- Examples must exercise their stated triggers and identify kind-only versus composed results. A child-only example that requires parent-established placement must start from that layout. Missing parent formatting does not justify extra child rules or architectural workarounds.
- Keep rationale and decision history in ADRs; ADR references belong in the spec index, not binding specs.
- Keep ticket references, implementation guidance, source/test file paths, defect history, test-migration instructions, and delivery status out of specs, including the spec index. Put them in implementation tickets; record observed coverage gaps in the coverage audit.
- Before finalizing, check consistency across owning/shared contracts, glossary, examples, and coverage; verify stated width calculations and links. When shortening, locate each removed requirement's surviving authoritative clause and preserve uniquely recorded decisions. Resolve behavioral disagreements explicitly rather than hiding them through editing.

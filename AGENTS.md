## Background

This solution provides a set of an opinionated C# Analyzers and Formatters for Roslyn .NET Platform.

## General instruction

- Supported .NET: the latest LTS and STS releases (currently .NET 10 and .NET 11). Test fixtures compile against .NET 11 reference assemblies by default, so they use current language and runtime features directly.
- When asking about or describing formatting behavior, show complete `Before` and `After` code blocks with real line breaks and indentation. Use inline `⏎` notation only for quick questions, never in specs. Show max line length with `↓` if applicable.
- Write multiline test fixtures as raw string literals (`"""`) with real line breaks and indentation, including literal tabs where needed. Use escaped strings when exact line-ending characters are the subject of the test. Write an escaped multiline string as one literal per line, each ending with its line-ending escape and a trailing `+`, and wrap the statement or test in `#pragma warning disable ASCA0001` / `restore` at column 0 so the formatter keeps the trailing operators.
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

### [Formatter workflow](.agents/skills/formatter-workflow/SKILL.md)

Use this skill for formatter behavior, syntax-class formatters, implementation, and review.

### Known behavior

Before reporting or auditing formatter defects, read `docs/known-behavior.md`; record new by-design decisions and deferrals there.

### Issue tracker

Track work in GitHub Issues using `gh`. Before tracker operations, read `docs/agents/issue-tracker.md`.

Before starting work on an open GitHub issue, [claim it](docs/agents/issue-tracker.md#issue-work-operations): assign yourself first, then set and verify the native **In progress** status.

### Triage labels

Use the five canonical triage labels. Before triaging, read `docs/agents/triage-labels.md`.

### Domain docs

Single-context: root `GLOSSARY.md` and `docs/adr/`. Before exploring domain concepts or decisions, read `docs/agents/domain.md`.

### Performance testing

Before running benchmarks, profiling, or recording dated results (`docs/performance/YYYY_MM_DD_HHmm.md`), read `docs/performance/README.md`.

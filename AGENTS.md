## Background

This solution provides a set of an opinionated C# Analyzers and Formatters for Roslyn .NET Platform.

## General instruction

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

### Formatter workflow

When discussing formatter behavior, migrating a syntax kind, implementing a formatting feature, or resuming formatter test or implementation review, use [formatter-workflow](.agents/skills/formatter-workflow/SKILL.md). Explicit invocation: `$formatter-workflow`.

Before defining or testing behavior, read [common defaults](docs/agents/formatter-common-rules.md). Before implementation or review, read [ownership guidance](docs/agents/formatter-architecture.md). Discover reusable operations in `src/CodeAnalysis.CSharp/Extensions/` and focused tests in `tests/CodeAnalysis.CSharp.Tests/Extensions/`. For unmigrated requirements, follow [source authority](docs/specs/structural-honesty/index.md#sources-and-status).

### Issue tracker

Track work in GitHub Issues using `gh`. Before tracker operations, read `docs/agents/issue-tracker.md`.

### Triage labels

Use the five canonical triage labels. Before triaging, read `docs/agents/triage-labels.md`.

### Domain docs

Single-context: root `GLOSSARY.md` and `docs/adr/`. Before exploring domain concepts or decisions, read `docs/agents/domain.md`.

---
applyTo: '**'
---
The file provides common instructions and conventions for agents.

## Background

This solution provides a set of an opinionated C# Analyzers and Formatters for Roslyn .NET Platform.

## General instruction
- Be concise.
- Follow existing patterns and conventions.
- Keep diffs small; reuse code; avoid new layers unless needed.
- Avoid dead code, unused usings, and large methods; refactor into smaller, focused methods or types.
- Use libraries, packages and frameworks already in the solution. No new libraries unless explicit user permission. Ask for permission if needed.
- If my request is vague or missing details, explain the problem and ask for clarifications and confirmation before proceeding.
- When asking about or describing formatting behavior, show complete `Before` and `After` code blocks with real line breaks and indentation. Use inline `⏎` notation only for quick questions, never in specs.

## Check Report

- For code changes warranting a build or tests, include this report in the final response. Use ❌ in the header if any check failed, ⚪ if none ran.
- Example (use the actual command and scope—solution or test project—and its result):
  **CI Check Report ✅** (Mock MCP API)
  - 🏗️ Build: `dotnet build apps/onv-onix-mock-mcp-api/Onix.MockMcp.slnx` — passed ✅ (or failed ❌ / not run ⚪)
  - 🧪 Tests: `dotnet test apps/onv-onix-mock-mcp-api/Onix.MockMcp.slnx` — `<passed> / <total>` passed ✅ (or failed ❌ / not run ⚪; include counts when available)


## Agent skills

### Issue tracker

Issues and specs live in GitHub Issues; use the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

Use the canonical labels `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, and `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

Before explaining, implementing, testing, or reviewing formatting behavior, read:

- [CONTEXT.md](CONTEXT.md) for agreed domain vocabulary.
- [Sources and Status](docs/specs/structural-honesty/index.md#sources-and-status) for the meaning and authority of the article, specs, legacy Roslynator examples, current tests, and implementation. This section identifies confirmed decisions and explains how to resolve conflicting sources; inherited examples require validation for this iteration.
- The binding spec for a construct is its syntax-kind file under `docs/specs/structural-honesty/syntax/`. Files under `docs/specs/structural-honesty/legacy/` are previous-iteration material: consult them for ideas, never treat them as requirements.

This is a single-context repository with root `CONTEXT.md` and `docs/adr/`. See [docs/agents/domain.md](docs/agents/domain.md) for the glossary and ADR workflow.

### Writing specs

Specs are prescriptive contracts for desired behavior: scope, ownership, rules, examples, and required coverage. Keep them independent of implementation and delivery history. Put implementation guidance, source/test file paths, ticket references, defect history, and test-migration instructions in the implementation ticket. Record observed coverage gaps in the coverage audit and delivery status in the spec index.

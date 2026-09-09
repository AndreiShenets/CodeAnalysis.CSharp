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

## Development workflow

- Report format:
  - 🏗️ Build: `dotnet build CodeAnalysis.CSharp.slnx` — passed ✅ (use "failed ❌" or "not run ⚪" when applicable)
  - 🧪 Tests: `dotnet test  CodeAnalysis.CSharp.slnx` — passed ✅ (use "failed ❌" or "not run ⚪" when applicable)

## Why

The repository now has a working first structural-honesty slice for `EqualsValueClauseSyntax`, but the MVP requirements also call for invocation-like forms under the unified `ASCA0001` contract. The next change should extend the shared normalization core into invocation-shaped constructs while the design surface is still small enough to keep the canonical layout, trivia safety, and idempotence rules coherent.

## What Changes

- Add a new structural-honesty capability for invocation-like multiline layout covering argument lists, arguments, invocation expressions, and `await` expressions.
- Extend the shared `StructuralHonestySyntaxRewriter` and supported-syntax surface so analyzer and fixer continue to use the same normalization path for these constructs.
- Define canonical invocation-family behavior through spec scenarios and TDD-oriented task slices, including configuration-sensitive indentation and line-ending coverage where output changes.
- Preserve current safety boundaries by leaving unsupported or unsafe invocation-adjacent cases unchanged until they are explicitly supported.

## Capabilities

### New Capabilities
- `structural-honesty-invocation-like-layout`: Canonical multiline structural-honesty behavior for argument lists, arguments, invocations, and `await` wrappers under `ASCA0001`.

### Modified Capabilities

None.

## Impact

- Affected code in `src/CodeAnalysis.CSharp/StructuralHonesty.cs`, `src/CodeAnalysis.CSharp/StructuralHonestySyntaxRewriter.cs`, `src/CodeAnalysis.CSharp/StructuralHonestyDiagnosticAnalyzer.cs`, and `src/CodeAnalysis.CSharp.CodeFixes/StructuralHonestyFixProvider.cs`.
- New or expanded tests in `tests/CodeAnalysis.CSharp.Tests/` for analyzer, fixer, idempotence, trivia preservation, nested scenarios, and relevant `.editorconfig` variants.
- No new public diagnostic IDs, runtime dependencies, or nonstandard configuration features.

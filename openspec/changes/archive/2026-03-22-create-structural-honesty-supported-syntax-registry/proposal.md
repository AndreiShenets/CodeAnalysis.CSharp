## Why

The analyzer and code fix currently maintain overlapping supported-syntax decisions in separate places, which makes it easy for them to drift. A shared support source is needed before real syntax-family implementation begins so both paths stay aligned with the same supported-node contract.

## What Changes

- Add a shared supported-syntax capability for structural-honesty node selection.
- Define one source of truth for supported `SyntaxKind` values on `StructuralHonesty`.
- Require analyzer and fixer entry points to consume the shared support source rather than maintaining duplicated lists.

## Capabilities

### New Capabilities
- `structural-honesty-supported-syntax-registry`: Shared supported-node discovery for structural-honesty analysis and fixing through `StructuralHonesty`.

### Modified Capabilities

## Impact

- Affects `src/CodeAnalysis.CSharp/StructuralHonesty.cs`, `src/CodeAnalysis.CSharp/StructuralHonestyDiagnosticAnalyzer.cs`, and `src/CodeAnalysis.CSharp.CodeFixes/StructuralHonestyFixProvider.cs`.
- Introduces a shared source of truth on `StructuralHonesty` under `src/CodeAnalysis.CSharp/`.
- Reduces divergence risk without changing the public `ASCA0001` contract.

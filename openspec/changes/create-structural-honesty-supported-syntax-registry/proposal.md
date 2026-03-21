## Why

The analyzer and code fix currently maintain overlapping supported-syntax decisions in separate places, which makes it easy for them to drift. A shared registry is needed before real syntax-family implementation begins so both paths stay aligned with the same supported-node contract.

## What Changes

- Add a shared supported-syntax capability for structural-honesty node selection.
- Define one source of truth for supported `SyntaxKind` values and nearest supported ancestor resolution.
- Require analyzer and fixer entry points to consume the shared registry rather than maintaining duplicated lists.

## Capabilities

### New Capabilities
- `structural-honesty-supported-syntax-registry`: Shared supported-node discovery and ancestor resolution for structural-honesty analysis and fixing.

### Modified Capabilities

## Impact

- Affects `src/CodeAnalysis.CSharp/StructuralHonestyDiagnosticAnalyzer.cs` and `src/CodeAnalysis.CSharp.CodeFixes/StructuralHonestyFixProvider.cs`.
- Introduces a new shared source of truth under `src/CodeAnalysis.CSharp/`.
- Reduces divergence risk without changing the public `ASCA0001` contract.

## 1. Rewriter Foundation

- [ ] 1.1 Add the minimum `EqualsValueClauseSyntax` rewriter path needed to detect and normalize supported multiline `=` anchor layouts.
- [ ] 1.2 Add any small shared helper logic needed for indentation, token placement, or safety checks without expanding into unrelated families.

## 2. Behavioral Test Coverage

- [ ] 2.1 Add `NoDiagnostic` and `DiagnosticAndFix` tests for supported canonical and non-canonical multiline equals-value layouts.
- [ ] 2.2 Add `Idempotence`, `TriviaPreservation`, and nested-scenario tests for supported equals-value cases.
- [ ] 2.3 Add no-op coverage for unsupported or unsafe equals-value scenarios.

## 3. Configuration Coverage

- [ ] 3.1 Add relevant `max_line_length` coverage for equals-value-clause diagnostics and fixes.
- [ ] 3.2 Add relevant `indent_style`, `indent_size`, explicit `end_of_line`, and inferred line-ending coverage for equals-value-clause output.

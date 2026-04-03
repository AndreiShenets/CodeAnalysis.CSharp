## 1. Rewriter Scope

- [x] 1.1 Tighten `EqualsValueClause` host eligibility in `StructuralHonestySyntaxRewriter` to match the adopted declaration-host scope.
- [x] 1.2 Update `EqualsValueClause` rewrite logic so leading-`=` layouts are treated as attached value-leading forms instead of unsupported detached layouts.
- [x] 1.3 Preserve existing directive-adjacent and unsupported-host safety boundaries while extending supported `EqualsValueClause` behavior.

## 2. Test Coverage

- [x] 2.1 Add analyzer and code-fix tests for supported same-line `=` declaration-host layouts that currently remain uncovered.
- [x] 2.2 Add analyzer and code-fix tests for supported leading-`=` declaration-host layouts.
- [x] 2.3 Add or extend idempotence, trivia-preservation, nested/mixed, and unsupported-boundary tests for the updated `EqualsValueClause` contract.
- [x] 2.4 Extend configuration-oriented tests for `max_line_length`, indentation, and line-ending behavior where the accepted host layouts change output.

## 3. Validation

- [x] 3.1 Build the solution and fix any issues introduced by the `EqualsValueClause` changes.
- [x] 3.2 Run the structural-honesty test suite, including `StructuralHonestyTests.EqualsValueClause.cs`, and fix any failing cases.
- [x] 3.3 Review the implementation and tests against the updated OpenSpec and structural-honesty documentation to confirm the accepted leading-`=` behavior is covered consistently.

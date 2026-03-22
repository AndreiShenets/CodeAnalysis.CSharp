## 1. Shared support surface

- [x] 1.1 Extend the shared structural-honesty supported-kinds surface to include the invocation-like syntax kinds needed for this slice only when matching rewrite behavior is ready.
- [x] 1.2 Align analyzer registration and fixer target resolution with the expanded shared support surface so supported invocation-like nodes are discovered consistently.

## 2. Invocation-family normalization core

- [x] 2.1 Add shared helper logic in the structural-honesty rewriter for multiline invocation indentation, parenthesis placement, comma handling, and safe trivia movement.
- [x] 2.2 Implement `ArgumentListSyntax` normalization for canonical multiline opening and closing parenthesis placement plus comma-ended line behavior.
- [x] 2.3 Implement `ArgumentSyntax` normalization for named arguments and nested multiline argument content without changing argument semantics.
- [x] 2.4 Implement `InvocationExpressionSyntax` normalization so root and nested supported invocations use one canonical multiline layout.
- [x] 2.5 Implement `AwaitExpressionSyntax` normalization as a wrapper that composes with the invocation-family layout rules.
- [x] 2.6 Keep unsupported or unsafe invocation-adjacent constructs as no-op behavior, especially where directives or deferred chain-layout rules would make rewriting unsafe.

## 3. Verification

- [x] 3.1 Add analyzer and code-fix tests for canonical and non-canonical `ArgumentListSyntax` scenarios, including comments and nested cases.
- [x] 3.2 Add analyzer and code-fix tests for `ArgumentSyntax`, `InvocationExpressionSyntax`, and `AwaitExpressionSyntax`, including named arguments, mixed nesting, and trivia-preservation coverage.
- [x] 3.3 Add idempotence, post-fix compilation-safety, and unsupported-syntax no-op coverage for the invocation-like capability.
- [x] 3.4 Add configuration-sensitive tests for invocation-like output where `indent_style`, `indent_size`, or explicit `end_of_line` settings materially change canonical formatting.

## 4. Scope communication

- [x] 4.1 Update README-supported syntax and formatter-boundary documentation after the invocation-like capability is implemented and verified.

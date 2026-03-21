## Context

`FormattingOptions` and `FormattingOptionsBinder` already model `end_of_line`, but the editorconfig-focused test helpers currently expose only `max_line_length`, `indent_style`, and `indent_size`. The design work is about making line-ending expectations explicit in tests before formatter families start depending on them. Implementation examples may be consulted in `/mnt/s/Projects/CodeAnalysis.CSharp-main`, but this change remains governed by the requirements and conventions in the current repository.

## Goals / Non-Goals

**Goals:**
- Add one reusable path for structural-honesty tests to set `end_of_line` values.
- Define the expected test matrix for explicit line endings.
- Keep the change limited to testing infrastructure and specification-level behavior.

**Non-Goals:**
- Implement new formatter normalization logic unrelated to line endings.
- Change public analyzer or fixer contracts.
- Expand configuration surface beyond already approved MVP options.

## Decisions

### Use the existing `.editorconfig` test-helper pattern
The new support should extend the current helper model instead of introducing a parallel configuration mechanism. This keeps all structural-honesty configuration tests expressed through one familiar test API.

**Alternatives considered:**
- Use raw analyzer-config file setup in each test: rejected because it duplicates boilerplate and makes per-family coverage harder to maintain.
- Defer `end_of_line` until formatter implementation lands: rejected because requirements already include it and early slices should be fully testable.

### Treat explicit line endings as the supported test concern for this change
Tests should cover explicit `lf`/`crlf` configuration through the shared `.editorconfig` helper path and leave any broader line-ending behavior to future changes if needed.

**Alternatives considered:**
- Add inferred line-ending coverage now: rejected because this change is intentionally scoped to explicit `.editorconfig` configuration support.

## Risks / Trade-offs

- [Risk] Tests may overfit to helper implementation details rather than observable output. -> Mitigation: keep assertions centered on produced text and analyzer-config behavior.
- [Risk] Future syntax-family tests may skip explicit line-ending coverage. -> Mitigation: document the reusable explicit `lf`/`crlf` coverage pattern in this change and reference it from later slices.

## Context

`FormattingOptions` and `FormattingOptionsBinder` already model `end_of_line`, but the editorconfig-focused test helpers currently expose only `max_line_length`, `indent_style`, and `indent_size`. The design work is about making line-ending expectations explicit in tests before formatter families start depending on them. Implementation examples may be consulted in `/mnt/s/Projects/CodeAnalysis.CSharp-main`, but this change remains governed by the requirements and conventions in the current repository.

## Goals / Non-Goals

**Goals:**
- Add one reusable path for structural-honesty tests to set `end_of_line` values.
- Define the expected test matrix for explicit and inferred line endings.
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

### Treat explicit and inferred line endings as separate test concerns
Tests should distinguish between explicit `lf`/`crlf` configuration and inference from existing document text. These exercise different behaviors and should not be conflated.

**Alternatives considered:**
- Test only explicit line endings: rejected because requirements explicitly mention inference when settings are absent.

## Risks / Trade-offs

- [Risk] Tests may overfit to helper implementation details rather than observable output. -> Mitigation: keep assertions centered on produced text and analyzer-config behavior.
- [Risk] Future syntax-family tests may use inconsistent line-ending coverage. -> Mitigation: document the reusable coverage pattern in this change and reference it from later slices.

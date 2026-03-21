## Context

The repository already exposes one analyzer, one code fix provider, and one public diagnostic contract, but the shared rewriter currently does not implement any syntax-family normalization. `EqualsValueClauseSyntax` is the smallest slice that can exercise detection, fixing, idempotence, and trivia preservation without taking over unrelated whitespace responsibilities.

## Goals / Non-Goals

**Goals:**
- Implement the first structural-honesty rewriter behavior for `EqualsValueClauseSyntax`.
- Define one canonical multiline `=` anchor layout for supported cases.
- Bake in the full behavioral and relevant configuration test matrix from the beginning.

**Non-Goals:**
- Implement assignment expressions, parenthesized expressions, or broader value-anchor families in the same change.
- Broaden the formatter to own general whitespace or brace placement outside approved scope.
- Introduce preserve-input or relaxed-compatibility modes.

## Decisions

### Make `EqualsValueClauseSyntax` the first vertical slice
This family is small enough to implement safely yet rich enough to prove the analyzer/fixer/rewriter pipeline. It gives the project a concrete canonical-output contract before more complex invocation or chain layouts are attempted.

**Alternatives considered:**
- Start with a larger invocation-like family: rejected because it multiplies unknowns in layout, indentation, and comment handling too early.
- Start with documentation or generated-code behavior: rejected because those are important boundaries, but they do not prove core formatting behavior.

### Require full behavior-plus-configuration coverage from the first slice
The first implemented family should define the repository standard for tests: no-diagnostic, diagnostic-and-fix, idempotence, trivia preservation, nested coverage, and relevant configuration variants. This prevents configuration and safety cases from becoming follow-up debt.

**Alternatives considered:**
- Add only happy-path tests initially: rejected because the first slice is where the project sets its quality bar.

### Keep unsupported or unsafe shapes as no-op
The rewriter should not attempt partial or speculative normalization for unsupported `EqualsValueClauseSyntax` scenarios. Conservative no-op behavior keeps the first slice aligned with the repository's safety requirements.

**Alternatives considered:**
- Normalize every multiline equals-value shape immediately: rejected because unsupported cases should remain untouched until explicitly designed.

## Risks / Trade-offs

- [Risk] The first canonical layout may reveal helper needs for indentation or trivia handling. -> Mitigation: add only the minimum helper logic required for `EqualsValueClauseSyntax` and avoid speculative abstractions.
- [Risk] Configuration coverage could become too broad or repetitive. -> Mitigation: cover only options that can materially affect this family's output and document why each variant exists.

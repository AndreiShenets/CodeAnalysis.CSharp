## Purpose

TBD

## Requirements

### Requirement: Structural-honesty tests support explicit line-ending configuration
The test infrastructure SHALL allow structural-honesty analyzer and code-fix tests to set the `.editorconfig` `end_of_line` option to supported values and verify the resulting output.

#### Scenario: Explicit LF configuration in a structural-honesty test
- **WHEN** a structural-honesty test sets `end_of_line = lf`
- **THEN** the test infrastructure SHALL pass that option through analyzer config and allow assertions against LF output

#### Scenario: Explicit CRLF configuration in a structural-honesty test
- **WHEN** a structural-honesty test sets `end_of_line = crlf`
- **THEN** the test infrastructure SHALL pass that option through analyzer config and allow assertions against CRLF output

### Requirement: Structural-honesty slices reuse explicit line-ending coverage
Structural-honesty syntax-family tests SHALL reuse the explicit `lf` and `crlf` coverage pattern introduced by the shared test helper when line endings materially affect expected output.

#### Scenario: Future syntax-family test needs line-ending-sensitive output coverage
- **WHEN** a structural-honesty syntax-family slice adds configuration-sensitive output assertions
- **THEN** it SHALL cover relevant explicit `end_of_line = lf` and `end_of_line = crlf` cases through the shared test-helper pattern

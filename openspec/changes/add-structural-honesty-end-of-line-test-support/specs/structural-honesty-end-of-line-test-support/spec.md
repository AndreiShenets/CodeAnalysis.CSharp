## ADDED Requirements

### Requirement: Structural-honesty tests support explicit line-ending configuration
The test infrastructure SHALL allow structural-honesty analyzer and code-fix tests to set the `.editorconfig` `end_of_line` option to supported values and verify the resulting output.

#### Scenario: Explicit LF configuration in a structural-honesty test
- **WHEN** a structural-honesty test sets `end_of_line = lf`
- **THEN** the test infrastructure SHALL pass that option through analyzer config and allow assertions against LF output

#### Scenario: Explicit CRLF configuration in a structural-honesty test
- **WHEN** a structural-honesty test sets `end_of_line = crlf`
- **THEN** the test infrastructure SHALL pass that option through analyzer config and allow assertions against CRLF output

### Requirement: Structural-honesty tests cover inferred line endings
The structural-honesty test model SHALL support scenarios where line endings are inferred from the document when no explicit `end_of_line` option is supplied.

#### Scenario: Inferred line ending from input text
- **WHEN** a structural-honesty test omits the `end_of_line` option and provides input text with an existing line-ending style
- **THEN** the test suite SHALL be able to verify that the formatter preserves or infers that line-ending style according to the approved behavior

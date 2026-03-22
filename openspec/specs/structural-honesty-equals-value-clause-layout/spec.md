## Purpose

TBD

## Requirements

### Requirement: Structural-honesty analyzer reports non-canonical multiline equals-value clauses
The structural-honesty analyzer SHALL report `ASCA0001` for supported `EqualsValueClauseSyntax` instances whose multiline layout does not match the canonical structural-honesty form.

#### Scenario: Multiline equals-value clause uses a non-canonical anchor layout
- **WHEN** a supported `EqualsValueClauseSyntax` spans multiple lines and its `=` anchor layout differs from the canonical structural-honesty form
- **THEN** the analyzer SHALL report `ASCA0001`

#### Scenario: Multiline equals-value clause already matches the canonical layout
- **WHEN** a supported `EqualsValueClauseSyntax` already uses the canonical structural-honesty multiline layout
- **THEN** the analyzer SHALL report no diagnostic

### Requirement: Structural-honesty code fix normalizes supported equals-value clauses safely
The structural-honesty code fix SHALL rewrite supported `EqualsValueClauseSyntax` instances into the canonical multiline `=` anchor layout without introducing unsupported changes.

#### Scenario: Supported equals-value clause is fixed to canonical layout
- **WHEN** the code fix is applied to a supported `EqualsValueClauseSyntax` with a non-canonical multiline layout
- **THEN** it SHALL rewrite the node to the canonical structural-honesty multiline `=` anchor layout

#### Scenario: Unsupported equals-value edge case is encountered
- **WHEN** an `EqualsValueClauseSyntax` scenario is outside the explicitly supported safety boundary
- **THEN** the formatter SHALL leave it unchanged

### Requirement: Equals-value-clause layout preserves trivia and remains deterministic
The structural-honesty implementation for `EqualsValueClauseSyntax` SHALL preserve meaningful trivia attachment and produce stable output after a second pass.

#### Scenario: Comment remains attached after fix
- **WHEN** a supported `EqualsValueClauseSyntax` contains comments around the `=` token or value expression
- **THEN** the fixed output SHALL preserve those comments with the same logical construct

#### Scenario: Second pass produces no further changes
- **WHEN** the formatter is applied to an already normalized supported `EqualsValueClauseSyntax`
- **THEN** the output SHALL remain unchanged

### Requirement: Equals-value-clause tests cover relevant configuration variants
The first `EqualsValueClauseSyntax` slice SHALL include tests for every supported formatting option that can materially affect its canonical output.

#### Scenario: Narrower max line length affects supported layout decisions
- **WHEN** a supported `EqualsValueClauseSyntax` test is run with a narrower `max_line_length`
- **THEN** the test suite SHALL verify the expected canonical output or diagnostic behavior for that configuration

#### Scenario: Indentation and line-ending options affect output formatting
- **WHEN** a supported `EqualsValueClauseSyntax` test is run with supported indentation or line-ending configuration variants
- **THEN** the test suite SHALL verify the expected canonical output for each relevant configuration

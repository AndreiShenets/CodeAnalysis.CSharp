## MODIFIED Requirements

### Requirement: Structural-honesty analyzer reports non-canonical multiline equals-value clauses
The structural-honesty analyzer SHALL report `ASCA0001` for supported `EqualsValueClauseSyntax` instances whose multiline layout does not match the canonical structural-honesty value-anchor form, including accepted same-line `=` and leading-`=` host layouts.

#### Scenario: Multiline equals-value clause uses a non-canonical anchor layout
- **WHEN** a supported `EqualsValueClauseSyntax` spans multiple lines and its `=` anchor layout differs from the canonical structural-honesty form
- **THEN** the analyzer SHALL report `ASCA0001`

#### Scenario: Multiline equals-value clause already matches a supported canonical layout
- **WHEN** a supported `EqualsValueClauseSyntax` already uses the canonical structural-honesty multiline layout for its host, including same-line `=` and accepted leading-`=` forms
- **THEN** the analyzer SHALL report no diagnostic

### Requirement: Structural-honesty code fix normalizes supported equals-value clauses safely
The structural-honesty code fix SHALL rewrite supported `EqualsValueClauseSyntax` instances into the canonical multiline value-anchor layout for their supported host without introducing unsupported changes.

#### Scenario: Supported equals-value clause with same-line `=` is fixed to canonical layout
- **WHEN** the code fix is applied to a supported `EqualsValueClauseSyntax` whose non-canonical multiline layout keeps `=` on the declaration line
- **THEN** it SHALL rewrite the node to the canonical structural-honesty multiline value-anchor layout for that host

#### Scenario: Supported equals-value clause with leading `=` is fixed to canonical layout
- **WHEN** the code fix is applied to a supported `EqualsValueClauseSyntax` whose non-canonical multiline layout uses a leading-`=` continuation line
- **THEN** it SHALL keep the leading `=` attached to the introduced value and rewrite the value into the canonical structural-honesty multiline value-anchor layout for that host

#### Scenario: Directive-adjacent equals-value clause is normalized within supported bounds
- **WHEN** an `EqualsValueClauseSyntax` contains directive-adjacent trivia but its contained value expression can still be normalized safely within the existing directive structure
- **THEN** the formatter SHALL preserve the directive structure while normalizing the supported expression layout

#### Scenario: Unsupported equals-value edge case is encountered
- **WHEN** an `EqualsValueClauseSyntax` scenario is outside the explicitly supported safety boundary, such as an unsupported host form or trivia arrangement that cannot be normalized safely
- **THEN** the formatter SHALL leave it unchanged

### Requirement: Equals-value-clause layout preserves trivia and remains deterministic
The structural-honesty implementation for `EqualsValueClauseSyntax` SHALL preserve meaningful trivia attachment across supported same-line `=` and leading-`=` layouts and produce stable output after a second pass.

#### Scenario: Comment remains attached after fix
- **WHEN** a supported `EqualsValueClauseSyntax` contains comments around the `=` token or value expression
- **THEN** the fixed output SHALL preserve those comments with the same logical construct

#### Scenario: Second pass produces no further changes
- **WHEN** the formatter is applied to an already normalized supported `EqualsValueClauseSyntax`
- **THEN** the output SHALL remain unchanged

### Requirement: Equals-value-clause tests cover relevant configuration variants
The `EqualsValueClauseSyntax` slice SHALL include tests for every supported formatting option and supported host layout that can materially affect its canonical output.

#### Scenario: Narrower max line length affects supported layout decisions
- **WHEN** a supported `EqualsValueClauseSyntax` test is run with a narrower `max_line_length`
- **THEN** the test suite SHALL verify the expected canonical output or diagnostic behavior for that configuration

#### Scenario: Indentation and line-ending options affect output formatting
- **WHEN** a supported `EqualsValueClauseSyntax` test is run with supported indentation or line-ending configuration variants
- **THEN** the test suite SHALL verify the expected canonical output for each relevant configuration

#### Scenario: Supported host layouts are covered explicitly
- **WHEN** the `EqualsValueClauseSyntax` slice defines its executable coverage
- **THEN** the test suite SHALL include explicit cases for supported same-line `=` and leading-`=` layouts together with their supported declaration hosts

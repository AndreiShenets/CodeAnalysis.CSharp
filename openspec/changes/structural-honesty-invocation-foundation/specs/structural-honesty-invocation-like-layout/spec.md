## ADDED Requirements

### Requirement: Structural-honesty analyzer reports non-canonical multiline invocation-like layouts
The structural-honesty analyzer SHALL report `ASCA0001` for supported invocation-like constructs whose multiline layout does not match the canonical structural-honesty form.

#### Scenario: Multiline argument list uses a non-canonical layout
- **WHEN** a supported invocation-like construct contains an `ArgumentListSyntax` whose opening parenthesis, closing parenthesis, comma layout, or argument indentation differs from the canonical multiline form
- **THEN** the analyzer SHALL report `ASCA0001`

#### Scenario: Multiline invocation-like construct already matches the canonical layout
- **WHEN** a supported invocation-like construct already uses the canonical multiline structural-honesty layout
- **THEN** the analyzer SHALL report no diagnostic

### Requirement: Structural-honesty code fix normalizes supported invocation-like constructs through the shared core
The structural-honesty code fix SHALL rewrite supported invocation-like constructs through the shared normalization path so `ArgumentListSyntax`, `ArgumentSyntax`, `InvocationExpressionSyntax`, and `AwaitExpressionSyntax` normalize to one canonical multiline layout under `ASCA0001`.

#### Scenario: Supported invocation expression is fixed to canonical layout
- **WHEN** the code fix is applied to a supported `InvocationExpressionSyntax` with a non-canonical multiline layout
- **THEN** it SHALL rewrite the invocation and its supported invocation-like children into the canonical structural-honesty multiline form

#### Scenario: Supported await-wrapped invocation is fixed to canonical layout
- **WHEN** the code fix is applied to a supported `AwaitExpressionSyntax` wrapping a supported multiline invocation-like construct
- **THEN** it SHALL normalize the result using the same canonical invocation-family layout rules

### Requirement: Invocation-like normalization preserves argument semantics and meaningful trivia
The structural-honesty implementation for supported invocation-like constructs SHALL preserve argument meaning, comment attachment, and stable second-pass output.

#### Scenario: Named argument remains intact after fix
- **WHEN** a supported `ArgumentSyntax` includes a name colon and is rewritten as part of a supported multiline invocation-like construct
- **THEN** the fixed output SHALL preserve the same named-argument semantics

#### Scenario: Comments remain attached after invocation-like fix
- **WHEN** a supported invocation-like construct contains comments around parentheses, commas, arguments, or an `await` keyword
- **THEN** the fixed output SHALL preserve those comments with the same logical construct

#### Scenario: Second pass produces no further invocation-like changes
- **WHEN** the formatter is applied to an already normalized supported invocation-like construct
- **THEN** the output SHALL remain unchanged

### Requirement: Invocation-like support respects the current safety boundary
The structural-honesty formatter SHALL leave unsupported or unsafe invocation-adjacent constructs unchanged until explicit support is added.

#### Scenario: Invocation-like construct depends on unsupported chain behavior
- **WHEN** a multiline invocation-like construct would require unsupported chain-layout or other deferred continuation rules to normalize safely
- **THEN** the formatter SHALL leave that unsupported portion unchanged

#### Scenario: Invocation-like construct is adjacent to directive trivia
- **WHEN** a supported invocation-like construct contains directive trivia that would make token or trivia movement unsafe
- **THEN** the formatter SHALL leave it unchanged

### Requirement: Invocation-like tests cover relevant configuration and nesting variants
The invocation-like capability SHALL include tests for analyzer, fixer, idempotence, trivia preservation, nested or mixed constructs, and supported formatting options that materially affect canonical output.

#### Scenario: Indentation configuration affects invocation-like output
- **WHEN** a supported invocation-like test is run with `indent_style` or `indent_size` values that change indentation
- **THEN** the test suite SHALL verify the expected canonical output for those configurations

#### Scenario: Explicit line-ending configuration affects invocation-like output
- **WHEN** a supported invocation-like test is run with supported explicit `end_of_line` settings
- **THEN** the test suite SHALL verify the expected canonical output for each relevant line-ending configuration

#### Scenario: Nested invocation-like construct remains supported inside another supported family
- **WHEN** a supported invocation-like construct appears inside another supported structural-honesty family such as an equals-value clause or assignment-like layout
- **THEN** the test suite SHALL verify the expected canonical output for the mixed scenario

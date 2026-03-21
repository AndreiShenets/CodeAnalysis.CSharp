## ADDED Requirements

### Requirement: Structural-honesty support discovery uses one shared registry
Structural-honesty analysis and fixing SHALL use one shared source of truth for determining whether a syntax node kind is supported.

#### Scenario: Analyzer checks supported syntax
- **WHEN** the analyzer evaluates whether a syntax node kind belongs to the structural-honesty MVP surface
- **THEN** it SHALL use the shared structural-honesty supported-syntax registry

#### Scenario: Fixer checks supported syntax
- **WHEN** the code fix evaluates whether a syntax node or ancestor is eligible for structural-honesty fixing
- **THEN** it SHALL use the same shared structural-honesty supported-syntax registry

### Requirement: Structural-honesty fixer resolves the nearest supported ancestor consistently
The structural-honesty fixer SHALL resolve the nearest supported ancestor using shared logic aligned with the supported-syntax registry.

#### Scenario: Cursor is inside a supported structural-honesty construct
- **WHEN** the diagnostic span or caret location is inside a supported construct rather than on its outermost node
- **THEN** the fixer SHALL identify the nearest supported ancestor using the shared structural-honesty support logic

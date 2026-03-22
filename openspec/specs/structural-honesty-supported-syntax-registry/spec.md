## Purpose

TBD

## Requirements

### Requirement: Structural-honesty support discovery uses one shared registry
Structural-honesty analysis and fixing SHALL use one shared source of truth for determining whether a syntax node kind is supported.

#### Scenario: Analyzer checks supported syntax
- **WHEN** the analyzer evaluates whether a syntax node kind belongs to the structural-honesty MVP surface
- **THEN** it SHALL use the shared structural-honesty support source

#### Scenario: Fixer checks supported syntax
- **WHEN** the code fix evaluates whether a syntax node or ancestor is eligible for structural-honesty fixing
- **THEN** it SHALL use the same shared structural-honesty support source

### Requirement: Structural-honesty fixer targeting uses the shared supported kinds consistently
The structural-honesty fixer SHALL resolve its target by walking ancestors with logic aligned to the shared supported-syntax source.

#### Scenario: Cursor is inside a supported structural-honesty construct
- **WHEN** the diagnostic span or caret location is inside a supported construct rather than on its outermost node
- **THEN** the fixer SHALL identify the nearest supported ancestor by consulting the shared structural-honesty support source during ancestor traversal

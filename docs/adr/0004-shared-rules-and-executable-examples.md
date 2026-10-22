---
status: accepted
---

# Shared rules and executable examples

Per-syntax-kind specifications repeated shared behavior, fixture examples, and coverage lists alongside implementation and tests. Maintaining each representation made routine changes expensive and obscured which decisions generalized to new syntax. We replace those documents with reusable pattern contracts, reviewed executable examples, and separate architectural guidance.

Tests make concrete expectations executable but cannot prove universal rules, architectural ownership, or behavior not yet implemented. Shared contracts retain reusable rules and deliberate variants; implementation issues retain pending local decisions and coverage. This avoids both a second prose copy of every fixture and treating current implementation output as its own specification. Conflicts remain decisions to reconcile, not automatic precedence for whichever representation is easiest to change.

This changes where the decisions in [ADR 0001](0001-accepted-layouts-with-canonical-shapes.md), [ADR 0002](0002-structural-layout-without-inline-spacing-normalization.md), and [ADR 0003](0003-explicit-boundary-joining-before-layout.md) are maintained, without changing their accepted formatting behavior. Historical references to syntax specifications describe the former organization.

# Structural Honesty Contracts

Formatting behavior for `ASCA0001`: shared rules explain the patterns; reviewed analyzer/code-fix tests express concrete accepted and fixed layouts. Start with the relevant pattern below, then use the [executable-contract map](../../../tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests/README.md) to find cases and delivery gaps.

## Sources And Status

| Source | Responsibility |
| --- | --- |
| Shared contracts below | General behavior, applicability, deliberate pattern variants, and coverage obligations |
| Reviewed active analyzer/code-fix tests | Executable accepted, diagnostic, and fixed examples within the implemented scope |
| Implementation issues | Agreed pending behavior, unresolved decisions, and missing coverage; link to shared rules and record local acceptance criteria |
| [Implementation conventions](../../agents/formatter-implementation.md) and [cooperation boundaries](../../agents/formatter-cooperation.md) | Architectural constraints that output examples cannot establish |
| [Glossary](../../../GLOSSARY.md) | Agreed terminology |
| [ADRs](../../adr/) | Decision rationale and history |
| Implementation | Realizes the contracts; observed output does not establish intended behavior |
| [Original article](https://github.com/AndreiShenets/AndreiShenets/blob/main/code-style-holy-wars/README.md), [legacy family material](legacy/), and legacy Roslynator examples | Motivation and historical proposals; adopt behavior explicitly before using it as a requirement |

Shared rules and executable examples are complementary obligations. A conflict is a defect or an unresolved decision, not permission to choose whichever source is easiest to change. Establish the agreed behavior before changing a rule or expectation. Passing tests establish only the cases they exercise; skipped, historical, or implementation-derived fixtures are not automatically approved requirements.

Pattern applicability records agreed behavior, not delivery status. A test preserving an unimplemented parent's boundaries does not prohibit that parent's future formatting. Keep those gaps in implementation issues and the [coverage audit](../../coverage/structural-honesty/README.md); distinguish owner-only preservation from composed results.

## Shared Rules

- [Foundation](foundation.md): preservation, processing, structural indentation, width, configuration, and safety.
- [Attachment and delimiters](attachment-and-delimiters.md): role relationships, guarded boundaries, and comment ownership.
- [Delimited lists](delimited-lists.md): shared entry/closer shape, empty and omitted profiles, and list-specific variations.
- [Sequences](sequences.md): attributes, base entries, and constraint-clause interiors.
- [Constraint sections](constraint-sections.md): all-host clause starts and whole-section placement before clause expansion.
- [Declarations](declarations.md): flat headers, body attachment, terminators, and ordered width fallbacks.
- [Bodies and containers](bodies-and-containers.md): statement/member boundaries, grouping, and compilation-unit sections.
- [Leading parts](leading-parts.md): arrows, initializer colons, attachment, and partially separated components.
- [Test contract](test-contract.md): global coverage matrix and how to extend executable contracts.
- [Exclusions](exclusions.md): explicitly excluded behavior.

## Extending Behavior

1. Map the new construct's roles to existing patterns and inspect representative tests. Direct applications of agreed patterns are defaults; state the mapping rather than reconfirming inherited rules.
2. Identify owned boundaries, delegated interiors, trigger spans, baselines, width eligibility/order, and any contextual cooperation. Ask about ambiguous mappings, new behavior, or exceptions before asserting an output.
3. Record new reusable decisions in their shared home. Record local decisions in the issue's acceptance criteria, then express them as reviewed tests during implementation. Explain non-obvious exceptions briefly beside those tests; no separate per-kind specification is required.
4. Implement through existing architectural seams, apply the coverage matrix, and reconcile the issue's pending criteria. Keep tests and shared rules consistent without duplicating fixture galleries in prose.

## Decision History

- [Accepted layouts and canonical shapes](../../adr/0001-accepted-layouts-with-canonical-shapes.md)
- [Structural layout without inline-spacing normalization](../../adr/0002-structural-layout-without-inline-spacing-normalization.md)
- [Explicit boundary joining before layout](../../adr/0003-explicit-boundary-joining-before-layout.md)
- [Shared rules and executable examples](../../adr/0004-shared-rules-and-executable-examples.md)

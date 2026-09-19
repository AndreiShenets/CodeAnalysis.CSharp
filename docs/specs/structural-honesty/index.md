# Structural Honesty Specs

## Purpose

This folder collects formatting rules and examples for the structural-honesty formatter under `ASCA0001`. It was inherited from an earlier iteration and has been partially revised for the current one.

The specs are organized by formatting family rather than by raw Roslyn syntax kind. This keeps shared rules centralized while still listing the syntax kinds and constructs that belong to each family.

## Sources And Status

| Source | Meaning and use |
| --- | --- |
| [Original article](https://github.com/AndreiShenets/AndreiShenets/blob/main/code-style-holy-wars/README.md) | Motivation and visual-design principles: readability, grouping, alignment, and stability under edits. Its examples provide context rather than an exhaustive current formatting contract. |
| [Domain glossary](../../../CONTEXT.md) | Agreed terminology for this iteration. Defines the concepts used to discuss formatting; detailed rules and implementation decisions belong elsewhere. |
| [Architecture decisions](../../adr/) | Decisions that are hard to reverse and would be surprising without context. They settle conflicts between the other sources. |
| [Family specs in this folder](#structure) | Working behavioral specifications with useful examples and proposed coverage. They mix inherited requirements with the confirmed clarifications below; the remaining rules, examples, MVP scope, and completeness have not been fully validated for this iteration. |
| [Legacy Roslynator tests](../../tests/RCS1271FixStructuralHonestyTests.cs) | Historical examples from work in another code-analysis project. Both uncommented and commented-out cases are useful evidence of intended or explored behavior. This file is outside the current solution's test project, and neither its expectations nor its diagnostic markup are automatically binding for this iteration. |
| [Current solution tests](../../../tests/CodeAnalysis.CSharp.Tests/) | Executable expectations for this repository's implementation. They may also contain leftovers from earlier iterations; their presence alone does not establish complete coverage or settle current intent. |
| [Current implementation](../../../src/) | Evidence of what has been implemented so far. Its supported scope can be narrower than the behavior described in the specs. |

### Confirmed Clarifications For This Iteration

These points have been discussed and accepted. Their confirmation does not validate every other rule or example in the linked files.

- [Accepted layouts and canonical shapes](../../adr/0001-accepted-layouts-with-canonical-shapes.md): author freedom applies only to whether a short block expands; once a trigger is met, the block takes its single deterministic canonical shape.
- [Accepted layouts and assignment placement](statements/returns-yields-and-body-expressions.md): a short assigned expression may stay inline or start on an author-selected indented line; an expression that is itself multiline starts below the assignment.
- [Block classification and line length](foundation.md): a block is multiline when its start and end lines differ, including breaks within comments or literals. Line length includes the whole source line, including leading whitespace.
- [Leading parts](attachment-and-delimiters.md): `await`, `return`, and `yield return` belong to the following block's beginning and do not introduce breaks after themselves; combining them as `return await` does not change this.
- [Chains](expressions/chains.md): the additional single-line expansion condition is a line longer than 80 characters with at least three structural hops. Any multiline part also requires chain expansion. `.`, `?.`, and `!.` have equivalent layout roles and lead continuation lines. A single-line initial call may stay together, but its access still counts; nested chains have independent hop counts.
- [Comment ownership](attachment-and-delimiters.md#comment-ownership): same-line trailing comments stay with the preceding entry, including the last entry; standalone comments between entries belong to the following entry.

### Using These Materials

Use the glossary for vocabulary and the relevant family spec and examples to investigate a particular behavior. Resolve contradictions against the confirmed decisions for this iteration; when those do not settle the question, clarify that specific case rather than assuming the article, an inherited spec, a historical test, or the implementation is automatically authoritative.

As behavior is confirmed, update its family spec and capture the expected result in current executable tests when implementing it. Track implementation tasks and acceptance criteria in GitHub Issues, following the [issue-tracker conventions](../../agents/issue-tracker.md). Additional domain modeling is useful when a case reveals a missing concept or an unclear boundary; exhaustive formatting decisions can be made as the relevant work arises.

## Structure

- [foundation.md](foundation.md): cross-cutting mechanics, trigger model, comment handling, configuration, and fallback order
- [attachment-and-delimiters.md](attachment-and-delimiters.md): shared ownership rules for hosts, attached blocks, leading parts, and comment placement
- [test-contract.md](test-contract.md): global test matrix and coverage obligations
- [exclusions.md](exclusions.md): constructs that are explicitly outside formatter scope
- [expressions/](expressions/): expression families and attached block forms
- [declarations/](declarations/): declaration signatures, generic headers, and expression-bodied members
- [statements/](statements/): statement headers, guards, and statement-hosted expression rules

## Family Map

### Expressions

- [expressions/chains.md](expressions/chains.md)
  - member-access chains
  - conditional-access chains
  - chained element access
  - null-forgiving chain hops
- [expressions/invocation-and-blocks.md](expressions/invocation-and-blocks.md)
  - invocation-like forms
  - attached `(...)`, `[...]`, and `{...}` blocks
  - casts, `typeof`, `nameof`, `default(...)`, `stackalloc`
  - raw strings, tuples, collection expressions
- [expressions/operators-and-conditionals.md](expressions/operators-and-conditionals.md)
  - arithmetic, boolean, coalesce, `is`, `as`
  - unary operators
  - ternary conditionals
  - `await`, `throw`, `new`, spread `..`, `ref`-family leading parts
- [expressions/object-creation-and-data-shapes.md](expressions/object-creation-and-data-shapes.md)
  - object creation
  - target-typed `new`
  - object, collection, array, anonymous-object, and `with` initializers
  - enum member values
- [expressions/patterns-switch-query.md](expressions/patterns-switch-query.md)
  - recursive, property, and list patterns
  - pattern combinators
  - switch expressions and switch arms
  - query expressions

### Declarations

- [declarations/signatures-and-generics.md](declarations/signatures-and-generics.md)
  - parameter lists
  - primary constructors
  - generic parameter and type argument fallback rules
  - base lists
  - `where` clauses
  - delegate declarations
- [declarations/expression-bodies.md](declarations/expression-bodies.md)
  - expression-bodied methods, properties, indexers, operators, conversions
  - lambda expressions
  - anonymous methods

### Statements

- [statements/headers-and-guards.md](statements/headers-and-guards.md)
  - `if`, `while`, `do`, `for`, `foreach`, `lock`, `using`, `fixed`, `checked`, `unchecked`
  - `catch when`
  - `case ... when ...`
- [statements/returns-yields-and-body-expressions.md](statements/returns-yields-and-body-expressions.md)
  - assignment statements
  - deconstruction assignments and declarations
  - local `ref` declarations and assignments
  - `return`, `yield return`, `yield break`
  - expression formatting inside block-bodied members and local functions

## Notes

- Confirmed behavior should be reflected consistently in the relevant spec and current executable tests.
- Inherited references to canonical output and MVP describe the earlier iteration unless confirmed above or in a current issue.
- Future additions should extend this tree rather than creating one file per syntax kind unless a family becomes too large to manage.

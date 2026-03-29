# Structural Honesty Specs

## Purpose

This folder captures the canonical MVP formatting rules for the structural-honesty formatter under `ASCA0001`.

The specs are organized by formatting family rather than by raw Roslyn syntax kind. This keeps shared rules centralized while still listing the syntax kinds and constructs that belong to each family.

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

- Tests remain the authoritative executable contract for exact canonical output.
- These docs define intended behavior, grouping, and scope boundaries for MVP.
- Future additions should extend this tree rather than creating one file per syntax kind unless a family becomes too large to manage.

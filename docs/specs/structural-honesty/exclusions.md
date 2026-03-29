# Exclusions

## Purpose

This spec lists syntax families that are explicitly outside structural-honesty formatter scope for MVP.

## Excluded Constructs

### Using directives

The formatter does not rewrite:

- `using ...;`
- `using static ...;`
- `global using ...;`
- `global using static ...;`
- `using Alias = ...;`

### Namespace declarations

The formatter does not rewrite qualified names in namespace declarations.

### Malformed or non-compiling code

The formatter does not analyze or fix constructs that depend on parser recovery, missing tokens, skipped tokens, or otherwise unfinished source.

## Not Excluded

The following remain in scope even when they look declaration-like:

- type base lists
- primary constructor parameter lists
- expression-bodied members
- `where` clauses
- attached argument, element, and initializer blocks

Declaration modifier prefixes such as `public sealed record Name` or `private static class Name` are not reformatted by themselves, but supported suffix structures attached after the identifier remain in scope.

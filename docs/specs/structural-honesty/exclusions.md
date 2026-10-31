# Exclusions

Explicit exclusions from structural-honesty formatting.

## Excluded Constructs

### Using directives

The formatter does not rewrite:

- `using ...;`
- `using static ...;`
- `global using ...;`
- `global using static ...;`
- `using Alias = ...;`

This protects their complete interiors, including descendant generic names and type-argument lists; independently supported children do not bypass this exclusion.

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

Declaration-prefix formatting belongs to each declaration's contract, including [methods](syntax/method-declaration.md) and [constructors](syntax/constructor-declaration.md). Missing contracts for other declaration kinds do not exclude their independently supported children; apply the [all-host default](foundation.md#all-host-default).

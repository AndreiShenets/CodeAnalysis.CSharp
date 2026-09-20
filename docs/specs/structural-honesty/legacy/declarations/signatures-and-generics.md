> **Status: previous iteration — not a source of truth.** This file is inherited from the earlier family-based specs. Use it for ideas and examples to consider; binding rules for this iteration live in [`../../syntax/`](../../syntax/) and the shared rules in [`../../index.md`](../../index.md).

# Signatures And Generics

## Scope

This spec covers declaration signatures and generic headers.

## Included Constructs

- method, constructor, local-function, operator, conversion, property, indexer, and delegate signatures
- primary constructor parameter lists on types
- base and interface lists
- generic parameter lists and generic type-argument fallback formatting
- `where` clauses on members, delegates, and types

## Canonical Shape

- multiline parameter lists use one parameter per line with a closing delimiter on its own aligned line
- parameter modifiers stay attached to the parameter declaration line
- multiline attribute arguments may move the attributed parameter or declaration content to the next line
- base lists move `:` to its own continuation line with one base type per line
- each `where` clause is on its own line
- when a `where` clause is too long, `:` moves to the next indented line and constraints format one per line
- generic `<...>` splitting is a last-resort fallback only after normal canonical formatting has been applied
- if a line is still too long after accepted mechanics, it stays as-is

Declaration-leading modifier prefixes such as `public sealed record Name` are not reformatted by themselves.

> Superseded for methods: `where` clauses may share the header line or have their own lines and are currently left as authored; `) =>` followed by the expression on the next line is the default fix output, not the only accepted form. See [syntax/method-declaration.md](../../syntax/method-declaration.md).

## Examples

Before:

```csharp
class C
{
    private static string GetValue(string firstArgument, string secondArgument, string thirdArgument) => string.Empty;
}
```

## Test Contract

Applies full global matrix: Yes

### Always Required
- canonical/no-diagnostic
- non-canonical/diagnostic+fix
- idempotence
- framework-backed post-fix compilation safety

### Conditionally Applicable
- Trivia preservation: Applies
- Nested/mixed: Applies
- Configuration variants: Applies
- Unsupported boundary: Applies
- Directive handling: Applies
- Comment-placement edge cases: Applies

### Additional Required Cases
- multiline parameter-list closing-delimiter behavior
- generic `<...>` fallback as last resort
- `where` clause internal wrapping
- primary constructor and delegate coverage

After:

```csharp
class C
{
    private static string GetValue(
        string firstArgument,
        string secondArgument,
        string thirdArgument
    ) =>
        string.Empty;
}
```

Before:

```csharp
class ValueProvider<TSource, TResult> where TSource : class where TResult : BaseType, IFirstVeryLongInterface, ISecondVeryLongInterface, new()
{
}
```

After:

```csharp
class ValueProvider<TSource, TResult>
    where TSource : class
    where TResult 
        : BaseType,
        IFirstVeryLongInterface,
        ISecondVeryLongInterface,
        new()
{
}
```

Before:

```csharp
class ValueProvider<VeryLongTypeNameOne, VeryLongTypeNameTwo, VeryLongTypeNameThree>
{
}
```

After:

```csharp
class ValueProvider<
    VeryLongTypeNameOne,
    VeryLongTypeNameTwo,
    VeryLongTypeNameThree
>
{
}
```

Before:

```csharp
class C : BaseType, IFirstInterface, ISecondInterface
{
}
```

After:

```csharp
class C
    : BaseType,
    IFirstInterface,
    ISecondInterface
{
}
```

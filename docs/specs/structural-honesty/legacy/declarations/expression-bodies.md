> **Status: previous iteration — not a source of truth.** This file is inherited from the earlier family-based specs. Use it for ideas and examples to consider; binding rules for this iteration live in [`../../syntax/`](../../syntax/) and the shared rules in [`../../index.md`](../../index.md).

# Expression Bodies

## Scope

This spec covers expression-bodied declarations and function-like inline bodies.

## Included Constructs

- expression-bodied methods
- expression-bodied properties
- expression-bodied indexers
- expression-bodied operators and conversions
- lambda expressions
- anonymous methods

## Canonical Shape

- default rule: keep `=>` on the declaration line
- exception: when a multiline parameter list is already required, move `=>` to its own indented line
- exception: when the declaration header stays single-line but the accepted `=>` exception has already been triggered by the current family rules, use the same indented-own-line form
- for lambdas, the lambda body acts as an independent body under the host anchor
- when a lambda parameter list becomes multiline, its `=>` moves to the same indented-own-line form
- anonymous methods act as independent bodies from their host anchor

Only one exception shape is allowed in MVP: the indented-own-line `=>` form.

> Superseded for methods: see the [reviewed method tests](../../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/MethodDeclaration/) for owned clause placement and the [arrow tests](../../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ArrowExpressionClause/) for arrow/expression boundaries.

## Examples

Before:

```csharp
class C
{
    private string Value => service.GetClient().GetRepository().GetValue();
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
- default `=>` placement
- multiline-parameter-list `=>` exception
- lambda independent-body behavior
- anonymous-method body behavior

After:

```csharp
class C
{
    private string Value =>
        service
            .GetClient()
            .GetRepository()
            .GetValue();
}
```

Before:

```csharp
class C
{
    void M()
    {
        var selector = value => value.Service.GetClient().GetRepository().GetValue();
    }
}
```

After:

```csharp
class C
{
    void M()
    {
        var selector =
            value =>
                value
                    .Service
                    .GetClient()
                    .GetRepository()
                    .GetValue();
    }
}
```

Before:

```csharp
class C
{
    void M()
    {
        Func<string> selector = delegate () { return service.GetClient().GetRepository().GetValue(); };
    }
}
```

After:

```csharp
class C
{
    void M()
    {
        Func<string> selector =
            delegate ()
            {
                return service
                    .GetClient()
                    .GetRepository()
                    .GetValue();
            };
    }
}
```

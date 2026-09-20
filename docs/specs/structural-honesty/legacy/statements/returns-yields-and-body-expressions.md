> **Status: previous iteration — not a source of truth.** This file is inherited from the earlier family-based specs. Use it for ideas and examples to consider; binding rules for this iteration live in [`../../syntax/`](../../syntax/) and the shared rules in [`../../index.md`](../../index.md).

# Returns Yields And Body Expressions

## Scope

This spec covers value-anchor statements and expression formatting inside block-bodied members.

## Included Constructs

- assignment statements
- compound assignments
- multi-declarator local and field declarations
- deconstruction declarations and assignments
- local `ref` declarations and assignments
- `return`
- `yield return`
- `yield break`
- expression formatting inside block-bodied methods, constructors, operators, accessors, and local functions

## Canonical Shape

- assignment-like forms keep the assignment token attached to the host side, whether the token stays on the declaration or left-hand side line or leads the value from the next continuation line
- the value moves below when the value family is triggered
- an assigned expression that is itself multiline must start on the next indented line, even when every individual line is short
- a single-line assigned expression may remain inline when the whole line is short, or start on a correctly indented next line chosen by the author
- compound assignments follow the same rule as `=` assignments
- deconstruction left-hand sides stay together while the right-hand side value moves below
- `return` is a leading part of the returned expression's layout block; multiline formatting does not introduce a line break after it, including in `return await` forms
- `yield return` is likewise a leading part of the yielded expression's layout block and does not introduce a line break before the expression
- expression formatting inside block-bodied members uses the same rules as top-level expression formatting

## Examples

### Multiline assigned invocation

The invocation forms a layout block whose closing delimiter aligns with its beginning. Its indentation is independent of the declaration's text width, so replacing `var` with an explicit type does not shift the invocation.

Before:

```csharp
var result = Calculate(
    first,
    second
);
```

After:

```csharp
var result =
    Calculate(
        first,
        second
    );
```

### Returned invocation with leading parts

Both leading parts belong to the beginning of the same layout block:

```csharp
return await CalculateAsync(
    first,
    second
);
```

### Assigned chain

Before:

```csharp
class C
{
    void M()
    {
        value = service.GetClient().GetRepository().GetValue();
    }
}
```

After:

```csharp
class C
{
    void M()
    {
        value =
            service
                .GetClient()
                .GetRepository()
                .GetValue();
    }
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
- statement assignments and compound assignments
- same-line and leading-`=` value-anchor layouts
- deconstruction left-hand-side preservation
- local `ref` declaration behavior
- block-bodied local-function expression cases

Before:

```csharp
class C
{
    void M()
    {
        var (first, second) = (service.GetClient().GetRepository().GetValue(), fallbackValue);
    }
}
```

After:

```csharp
class C
{
    void M()
    {
        var (first, second) =
            (
                service
                    .GetClient()
                    .GetRepository()
                    .GetValue(),
                fallbackValue
            );
    }
}
```

Before:

```csharp
class C
{
    IEnumerable<string> M()
    {
        yield return service.GetClient().GetRepository().GetValue();
    }
}
```

After:

```csharp
class C
{
    IEnumerable<string> M()
    {
        yield return service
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
        static string GetValue(Service service)
        {
            var value = service.GetClient().GetRepository().GetValue();
            return value;
        }
    }
}
```

After:

```csharp
class C
{
    void M()
    {
        static string GetValue(Service service)
        {
            var value =
                service
                    .GetClient()
                    .GetRepository()
                    .GetValue();
            return value;
        }
    }
}
```

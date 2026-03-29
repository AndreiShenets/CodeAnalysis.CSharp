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
- compound assignments follow the same rule as `=` assignments
- deconstruction left-hand sides stay together while the right-hand side value moves below
- `return`, `yield return`, and similar value-host statements use the same host-anchor rules already established for their expression families
- expression formatting inside block-bodied members uses the same rules as top-level expression formatting

## Examples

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
        yield return
            service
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

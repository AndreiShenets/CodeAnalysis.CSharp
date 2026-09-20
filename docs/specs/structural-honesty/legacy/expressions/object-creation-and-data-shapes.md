> **Status: previous iteration — not a source of truth.** This file is inherited from the earlier family-based specs. Use it for ideas and examples to consider; binding rules for this iteration live in [`../../syntax/`](../../syntax/) and the shared rules in [`../../index.md`](../../index.md).

# Object Creation And Data Shapes

## Scope

This spec covers object-creation families and multiline data-shape blocks.

## Included Constructs

- explicit object creation
- target-typed `new()`
- object initializers
- collection and array initializers
- anonymous object creation
- `with` expressions
- enum declarations and enum member values

## Canonical Shape

- the created value is anchored under its host assignment or containing expression; `return` remains a leading part of the created value's layout block
- constructor arguments format before the initializer block
- initializer `{` opens on its own line under the created value
- initializer entries use one entry per line
- initializer entry assignments use the same value-anchor rules as other assignments
- anonymous object creation follows the same block rules as named object creation

## Examples

Before:

```csharp
class C
{
    void M()
    {
        var value = new Person(service.GetName(), service.GetAge()) { Address = service.GetAddress(), Phone = service.GetPhone() };
    }
}
```

After:

```csharp
class C
{
    void M()
    {
        var value =
            new Person(
                service.GetName(),
                service.GetAge()
            )
            {
                Address = service.GetAddress(),
                Phone = service.GetPhone()
            };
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
- constructor-plus-initializer ordering
- initializer entry value-anchor behavior
- anonymous-object and `with` block forms
- target-typed `new()` behavior

Before:

```csharp
class C
{
    void M(Person person, Service service)
    {
        var value = person with { Name = service.GetClient().GetRepository().GetValue(), Address = address };
    }
}
```

After:

```csharp
class C
{
    void M(Person person, Service service)
    {
        var value =
            person with
            {
                Name = 
                    service
                        .GetClient()
                        .GetRepository()
                        .GetValue(),
                Address = address
            };
    }
}
```

Before:

```csharp
enum Values
{
    FirstValue = prefix + service.GetClient().GetRepository().GetValue(),
    SecondValue = 2
}
```

After:

```csharp
enum Values
{
    FirstValue =
        prefix
        + service
            .GetClient()
            .GetRepository()
            .GetValue(),
    SecondValue = 2
}
```

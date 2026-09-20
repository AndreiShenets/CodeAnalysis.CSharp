> **Status: previous iteration — not a source of truth.** This file is inherited from the earlier family-based specs. Use it for ideas and examples to consider; binding rules for this iteration live in [`../../syntax/`](../../syntax/) and the shared rules in [`../../index.md`](../../index.md).

# Patterns Switch And Query

## Scope

This spec covers pattern blocks, switch forms, and query-expression bodies.

## Included Constructs

- recursive and property patterns
- list patterns
- pattern combinators `and`, `or`, `not`
- switch expressions
- switch arms
- query expressions

## Canonical Shape

- multiline property and list patterns act as blocks with one entry per line
- `and` and `or` lead continuation lines
- `not` stays attached to its operand
- switch expressions act as independent bodies when multiline
- switch arm expressions keep `=>` on the pattern line and move the arm body to the next indented line when needed
- query expressions use one clause per line when multiline

## Examples

Before:

```csharp
class C
{
    bool M(Person person, Service service)
    {
        return person is { Name: service.GetClient().GetRepository().GetValue(), Address: address };
    }
}
```

After:

```csharp
class C
{
    bool M(Person person, Service service)
    {
        return person is
        {
            Name:
                service
                    .GetClient()
                    .GetRepository()
                    .GetValue(),
            Address: address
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
- nested property/list pattern blocks
- switch arm body promotion
- pattern combinator alignment
- query clause-per-line behavior

Before:

```csharp
class C
{
    string M(int value)
    {
        return value switch { 1 => firstValue, 2 => secondValue, _ => fallbackValue };
    }
}
```

After:

```csharp
class C
{
    string M(int value)
    {
        return value switch
        {
            1 => firstValue,
            2 => secondValue,
            _ => fallbackValue
        };
    }
}
```

Before:

```csharp
class C
{
    void M(IEnumerable<Person> people, Service service)
    {
        var value = from person in people where service.GetClient().GetRepository().IsAllowed(person) select person.Name;
    }
}
```

After:

```csharp
class C
{
    void M(IEnumerable<Person> people, Service service)
    {
        var value =
            from person in people
            where service
                .GetClient()
                .GetRepository()
                .IsAllowed(person)
            select person.Name;
    }
}
```

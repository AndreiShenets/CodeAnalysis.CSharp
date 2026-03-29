# Chains

## Scope

This spec covers continued access chains in expressions.

## Included Constructs

- `.` member access
- `?.` conditional access
- `->` pointer member access
- `!.` null-forgiving chain hops
- attached `[...]` and `?[]` element access within a chain
- property-ending chains and invocation-ending chains

## Trigger Rules

A chain becomes multiline when any of the following is true:

- the line exceeds `max_line_length`
- the chain contains more than two hops
- a required child block in the chain becomes multiline
- indentation, line-ending, or comment-placement normalization is required

`.` and `?.` count equally as hops. `!.` also counts as a chain hop. Plain `[]` does not count as a hop by itself.

## Canonical Shape

- Chains are host-anchored by their parent construct.
- Once multiline, the receiver starts on the anchored body line.
- Each continued hop appears on its own continuation line.
- `(...)`, `[...]`, and `{...}` blocks remain attached to the identifier or expression they belong to.
- If a multiline invocation appears in the middle of a chain, the next hop starts on a new continuation line after the closing `)`.

## Examples

Before:

```csharp
class C
{
    void M()
    {
        var value = service.GetClient().GetRepository().GetValue();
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
    void M(Service? service)
    {
        var value = service!.GetClient().GetRepository().GetValue();
    }
}
```

After:

```csharp
class C
{
    void M(Service? service)
    {
        var value =
            service
                !.GetClient()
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
        var value = service.GetClients(firstArgument, secondArgument, thirdArgument)[firstArgument, secondArgument, thirdArgument].GetValue();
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
            service
                .GetClients(
                    firstArgument,
                    secondArgument,
                    thirdArgument
                )[
                    firstArgument,
                    secondArgument,
                    thirdArgument
                ]
                .GetValue();
    }
}
```

## Comment And Directive Notes

- inter-hop comments attach to the following hop line
- directives are preserved and move with the canonical indentation of the hop slot they belong to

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
- hop-count triggering
- `.` / `?.` / `!.` / `->` continuation shapes
- chained attached `[...]` and `?[]` blocks
- split identifier-plus-block chain forms

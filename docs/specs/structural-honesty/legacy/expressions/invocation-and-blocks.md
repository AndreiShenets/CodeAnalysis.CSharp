> **Status: previous iteration — not a source of truth.** This file is inherited from the earlier family-based specs. Use it for ideas and examples to consider; binding rules for this iteration live in [`../../syntax/`](../../syntax/) and the shared rules in [`../../index.md`](../../index.md).

# Invocation And Blocks

## Scope

This spec covers invocation-like constructs and block-shaped expression forms attached to other expressions.

## Included Constructs

- invocation expressions
- argument lists and arguments
- named arguments
- `await`-wrapped invocations
- casts
- `typeof(...)`, `nameof(...)`, `sizeof(...)`, `default(...)`
- `stackalloc`
- raw string literals as value blocks
- tuples
- collection expressions

## Trigger Rules

- line exceeds `max_line_length`
- a child construct becomes multiline by its own family rules
- canonical comment placement, indentation, or explicit line-ending normalization is required

## Canonical Shape

- multiline argument and parameter-like blocks use one entry per line
- closing delimiters appear on their own aligned line
- empty blocks remain compact unless the standard trigger rule is met by comments
- comments before the first block entry attach to the first entry
- same-line trailing comments stay with their entry, including the last entry
- standalone comments after the last entry remain on their own line before the closing delimiter

## Examples

Before:

```csharp
class C
{
    void M()
    {
        GetValue(firstArgument, secondArgument, thirdArgument);
    }
}
```

After:

```csharp
class C
{
    void M()
    {
        GetValue(
            firstArgument,
            secondArgument,
            thirdArgument
        );
    }
}
```

Before:

```csharp
class C
{
    void M()
    {
        var value = (service.GetClient().GetRepository().GetValue(), fallbackValue);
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
    void M()
    {
        var value =
            stackalloc int[] { firstArgument, secondArgument, thirdArgument, fourthArgument };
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
            stackalloc int[]
            {
                firstArgument,
                secondArgument,
                thirdArgument,
                fourthArgument
            };
    }
}
```

Before:

```csharp
class C
{
    void M()
    {
        var value = """
            line one
            line two
            """;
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
            """
            line one
            line two
            """;
    }
}
```

## Notes

- expressions inside interpolated-string holes are left untouched
- raw strings act as blocks when the surrounding value anchor moves them
- attached keyword forms keep the keyword attached while their inner block may expand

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
- named arguments
- awaited invocations
- split identifier-plus-argument-list forms
- empty block comment ownership
- preservation of same-line trailing comments on the last argument during multiline expansion
- single-entry block expansion
- invocation expansion when an internal multiline comment separates the block's start and end lines, even with a single-line argument

> **Status: previous iteration — not a source of truth.** This file is inherited from the earlier family-based specs. Use it for ideas and examples to consider; binding rules for this iteration live in [`../../syntax/`](../../syntax/) and the shared rules in [`../../index.md`](../../index.md).

# Operators And Conditionals

## Scope

This spec covers operator-driven expression families.

## Included Constructs

- arithmetic and string-concatenation expressions
- boolean expressions
- coalesce expressions
- `is` and `as` expressions
- ternary conditional expressions
- prefix unary expressions
- postfix `++` and `--`
- `await`, `throw`, `new`, spread `..`, and `ref`-family leading parts in expression positions

## Trigger Rules

- the line exceeds `max_line_length`
- a subexpression is already multiline or becomes multiline by its own family rules
- indentation, line-ending, or canonical comment placement requires normalization

Operator expressions do not become multiline only because they contain more than two operands.

## Canonical Shape

- flat operators such as `+`, `??`, `&&`, `||`, `is`, and `as` lead continuation lines
- those flat operators do not receive extra indentation beyond the anchored expression level
- `?` and `:` in ternary conditionals lead continuation lines and are indented one level deeper than the condition line
- prefix unary operators remain directly attached to the operand with no inserted whitespace
- postfix `++` and `--` remain attached to the preceding operand segment
- `ref`, `in`, `out`, and `ref readonly` behave like leading parts and stay attached to the expression they lead

## Examples

Before:

```csharp
class C
{
    void M()
    {
        var value = prefix + service.GetClient().GetRepository().GetValue();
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
- flat operator alignment without extra operator indentation
- conditional `?` / `:` indentation
- prefix unary attachment without whitespace
- `ref` / `in` / `out` / `ref readonly` leading-part behavior

After:

```csharp
class C
{
    void M()
    {
        var value =
            prefix
            + service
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
    string M(bool usePrimary)
    {
        return usePrimary ? primary.GetValue() : fallback.GetValue();
    }
}
```

After:

```csharp
class C
{
    string M(bool usePrimary)
    {
        return usePrimary
            ? primary.GetValue()
            : fallback.GetValue();
    }
}
```

Before:

```csharp
class C
{
    ref int M(Service service)
    {
        return ref service.GetClient().GetRepository().GetValueReference();
    }
}
```

After:

```csharp
class C
{
    ref int M(Service service)
    {
        return ref service
            .GetClient()
            .GetRepository()
            .GetValueReference();
    }
}
```

Before:

```csharp
class C
{
    bool M(Service service)
    {
        return !service.GetClient().GetRepository().IsReady;
    }
}
```

After:

```csharp
class C
{
    bool M(Service service)
    {
        return !service
            .GetClient()
            .GetRepository()
            .IsReady;
    }
}
```

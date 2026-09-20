> **Status: previous iteration — not a source of truth.** This file is inherited from the earlier family-based specs. Use it for ideas and examples to consider; binding rules for this iteration live in [`../../syntax/`](../../syntax/) and the shared rules in [`../../index.md`](../../index.md).

# Headers And Guards

## Scope

This spec covers statement headers and guarded statement forms.

## Included Constructs

- `if`, `while`, `do while`, `for`, `foreach`, `switch`
- `lock`, `using`, `await using`, `fixed`
- `checked` and `unchecked`
- `catch when`
- `case ... when ...`

## Canonical Shape

- statement headers keep the leading statement keyword on the same line
- a statement header and its embedded statement do not stay on the same physical line when the embedded statement is split by structural-honesty rules
- multiple statements in the same containing scope do not stay on the same physical line
- when the header block becomes multiline, the internal `(...)` body formats as a block
- `for` headers use one line each for initializer, condition, and iterator sections when multiline
- comma-separated initializer or iterator sublists inside `for` may split one item per line when the subpart itself becomes multiline
- multiline `catch when` moves `when` to its own continuation line before the filter block
- multiline `case ... when ...` moves `when` to its own continuation line and starts the guard body on the next indented line

## Examples

Before:

```csharp
class C
{
    void M(Service service)
    {
        if (service.GetClient().GetRepository().IsReady)
        {
        }
    }
}
```

After:

```csharp
class C
{
    void M(Service service)
    {
        if (
            service
                .GetClient()
                .GetRepository()
                .IsReady
        )
        {
        }
    }
}
```

Before:

```csharp
class C
{
    void M(bool condition)
    {
        if (condition) return;
    }
}
```

After:

```csharp
class C
{
    void M(bool condition)
    {
        if (condition)
            return;
    }
}
```

Before:

```csharp
class C
{
    void M(bool condition)
    {
        if (condition)
        {
            DoWork(); Log();
        }
    }
}
```

After:

```csharp
class C
{
    void M(bool condition)
    {
        if (condition)
        {
            DoWork();
            Log();
        }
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
- multiline header-block behavior
- `for` section splitting and nested comma-list behavior
- `catch when` continuation-line form
- `case ... when ...` indented guard-body form

Before:

```csharp
class C
{
    void M(Service service)
    {
        try
        {
        }
        catch (Exception ex) when (service.GetClient().GetRepository().ShouldHandle(ex))
        {
        }
    }
}
```

After:

```csharp
class C
{
    void M(Service service)
    {
        try
        {
        }
        catch (Exception ex) 
            when (
                service
                    .GetClient()
                    .GetRepository()
                    .ShouldHandle(ex)
            )
        {
        }
    }
}
```

Before:

```csharp
class C
{
    void M(Service service, int value)
    {
        switch (value)
        {
            case 1 when service.GetClient().GetRepository().ShouldHandle(value):
                break;
        }
    }
}
```

After:

```csharp
class C
{
    void M(Service service, int value)
    {
        switch (value)
        {
            case 1
                when 
                    service
                        .GetClient()
                        .GetRepository()
                        .ShouldHandle(value):
                break;
        }
    }
}
```

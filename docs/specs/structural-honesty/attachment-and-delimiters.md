# Attachment And Delimiters

## Purpose

This spec defines how structural honesty classifies hosts, attached blocks, and leading parts. It also defines shared delimiter and comment ownership rules that apply across all formatter families.

## Role Model

Structural honesty classifies participating syntax into three roles.

### Hosts

Hosts own the outer placement decision for a multiline construct.

Examples:

- assignment-like hosts
- expression-bodied member headers
- lambda and anonymous-method hosts
- statement headers such as `if`, `for`, `catch`, `switch`

### Attached blocks

Attached blocks are delimiter-based regions that remain part of the identifier or expression they belong to.

Examples:

- `(...)`
- `[...]`
- `{...}`
- `<...>`

If an attached block belongs to an identifier, that block stays part of that identifier even when split across lines.

### Leading parts

Leading parts stay attached to the expression they introduce and do not become independent bodies.

Examples:

- `=` when it leads a declaration or assignment value on the next line
- `=>` when it leads an expression body on the next line
- `await`
- `return`
- `yield return`
- `throw`
- `new`
- spread `..`
- `ref`, `in`, `out`, `ref readonly`
- prefix unary operators

`await`, `return`, and `yield return` participate in the beginning of the following layout block. Multiline formatting does not introduce a line break after them or a separate indentation level for the expression they precede. This also applies when combined as `return await`.

`=` and `=>` may either end the host line or begin the continuation line where the owning syntax spec accepts both placements; see [leading-part placement](../../../CONTEXT.md) and the clarification in [ADR 0001](../../adr/0001-accepted-layouts-with-canonical-shapes.md). Syntax specs state required placements and which placement the formatter uses when it introduces the break itself. After an expanded method constraint section, `=>` must begin the body continuation line.

## Attached-Block Rules

- Every separate `(...)`, `[...]`, `{...}`, or `<...>` is treated as a block.
- If a block is attached to an identifier or access expression, it remains part of that identifier or access expression.
- Split identifier-plus-block forms still count as one attached construct.
- In a method header, detached type-parameter and parameter lists use the same header-continuation level as other direct components; they do not add another header level. Their interiors belong to their own kinds. In a [parameter list](syntax/parameter-list.md), parameters indent one level beyond the leading indentation of the `(` line, and `)` returns to that baseline, including when `(` is detached. A closing delimiter does not create a new body baseline.
- Empty blocks stay compact unless the standard trigger rule is met by internal comments or width.
- Whitespace-only empty [parameter lists](syntax/parameter-list.md) always collapse to `()` and do not expand for width. Comment-containing parameterless lists retain their shape; directives and disabled text remain protected.
- Single-entry blocks expand when the single entry becomes multiline.

## Split Forms

The following remain attached forms rather than detached bodies:

- declaration or assignment host on one line and leading `=` on the next line
- identifier on one line and `(` on the next line
- identifier plus `<...>` fallback plus `(...)`
- chained attached sequences such as `GetClients(...)[...]`

## Comment Ownership

- A comment before the first block entry attaches to the first entry, except opening-delimiter trailing comments retained by the owning syntax spec. In a parameter list, a same-line comment after `(` stays with `(` when the list expands.
- A standalone comment between entries attaches to the following entry.
- A leading comment precedes its following construct: when the comment's final line also contains that construct's first token, place the construct below the comment at its indentation baseline. This is a common comment-placement rule, independent of the construct's multiline classification. Preserve comment text and existing exterior gaps.
- A same-line trailing comment remains attached to its owning token or preceding entry, including the last entry, and stays beside it during formatting, subject to explicit relocation exceptions in the owning syntax spec.
- At owned boundaries, exactly one space precedes a same-line trailing comment, including after an opening delimiter. This spacing rule is shared across syntax kinds.
- A standalone comment after the last entry attaches to the closing token.
- A comment reattached to the closing token is placed on its own line immediately before the closing delimiter.
- Comments use the indentation of the block they attach to.

Comments and blank lines do not themselves introduce indentation levels. Preserve comment text, including all interior lines of multiline comments; changing whitespace before the first comment token is distinct from changing its contents. Apply the shared structural-gap rules around comments, with the explicit relocation exceptions in the owning syntax spec. Standalone comments inside a method-body block remain at statement indentation, including before its closing brace.

## Examples

### Leading comment before a construct

Before:

```csharp
class C
{
    /* exterior
       comment */ public void M() { }
}
```

After:

```csharp
class C
{
    /* exterior
       comment */
    public void M() { }
}
```

### Attached leading part

Before:

```csharp
class C
{
    string M()
    {
        var value
            = service.GetClient().GetRepository().GetValue();
    }
}
```

After:

```csharp
class C
{
    string M()
    {
        var value
            = service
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
    async Task M()
    {
        int result =
            await MyMethodAsync
                (
                    1
                );
    }
}
```

After:

```csharp
class C
{
    async Task M()
    {
        int result =
            await MyMethodAsync
                (
                    1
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

Before:

```csharp
class C
{
    void M()
    {
        GetValue(
            firstArgument, secondArgument /* keep */);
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
            secondArgument /* keep */
        );
    }
}
```

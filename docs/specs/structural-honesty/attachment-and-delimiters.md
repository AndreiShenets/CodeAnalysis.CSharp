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

Leading parts stay attached to the construct they introduce and do not become independent bodies.

Preserve authored line breaks between a leading part and its operand unless the owning syntax spec selects [whitespace-only boundary joining](foundation.md#whitespace-only-boundary-joining). The [arrow-clause contract](syntax/arrow-expression-clause.md#canonical-shape) joins a separated expression to a leading `=>`; the [constructor contract](syntax/constructor-declaration.md) joins a separated `base` or `this` to a leading initializer `:`. Each join inserts one space, only across whitespace and line endings. Protected separation follows the owning indentation rule: an expression below a leading arrow adds one level, while a separately placed initializer keyword stays at the initializer continuation level.

Examples:

- `=` when it leads a declaration or assignment value on the next line
- `=>` when it leads an expression body on the next line
- `:` when it leads a constructor initializer on the next line
- `await`
- `return`
- `yield return`
- `throw`
- `new`
- spread `..`
- `ref`, `in`, `out`, `ref readonly`
- prefix unary operators

`await`, `return`, and `yield return` participate in the beginning of the following layout block. Multiline formatting does not introduce a line break after them or a separate indentation level for the expression they precede. This also applies when combined as `return await`.

`=`, `=>`, and constructor-initializer `:` may either end the host line or begin the continuation line where the owning syntax spec accepts both [leading-part placements](../../../GLOSSARY.md). Preserve the authored placement unless the owning syntax spec requires a different one. Syntax specs state required placements and which placement the formatter uses when it introduces the break itself. After an expanded method constraint section or a separated constructor initializer, `=>` must begin the body continuation line. A trailing arrow or initializer colon does not join a separated operand.

## Attached-Block Rules

- Every separate `(...)`, `[...]`, `{...}`, or `<...>` is treated as a block.
- If a block is attached to an identifier or access expression, it remains part of that identifier or access expression.
- Split identifier-plus-block forms still count as one attached construct.
- Within their declaration contracts' scope, [methods](syntax/method-declaration.md#header) and [constructors](syntax/constructor-declaration.md) join a separated parameter opener to the preceding name (or method type-parameter child) with no space at a whitespace-only boundary. A constructor initializer likewise joins `base` or `this` to its argument opener with no space. Apply the shared joining rule before classification and width decisions, and again after required child moves; already-inline spacing remains unchanged.
- In a method or constructor header, a parameter list detached by protective trivia uses the same header-continuation level as other direct components; it does not add another header level. A detached method type-parameter list also uses that level, and its name / `<` boundary remains unchanged. List interiors belong to their own kinds. In a [parameter list](syntax/parameter-list.md), parameters indent one level beyond the expected structural level of `(`, and `)` returns to that baseline. Recalculate the baseline when joining attaches an opener. Authored whitespace does not determine that level. A closing delimiter does not create a new body baseline.
- Already-compact empty blocks stay compact unless the owning kind requires expansion. Authored multiline empty blocks are not collapsed.
- Empty [parameter lists](syntax/parameter-list.md) retain their authored single-line or multiline shape and do not expand for width alone. Structural gaps may be removed without joining parentheses; directives and disabled text remain protected.
- Single-entry blocks expand when the single entry becomes multiline.

## Split Forms

The following remain attached forms rather than detached bodies:

- declaration or assignment host on one line and leading `=` on the next line
- identifier on one line and `(` on the next line where the owning contract preserves that separation, including protective trivia in method and constructor headers
- identifier plus `<...>` fallback plus `(...)`
- chained attached sequences such as `GetClients(...)[...]`

## Comment Ownership

- A comment before the first block entry attaches to the first entry, except opening-delimiter trailing comments retained by the owning syntax spec. In a parameter list, a same-line comment after `(` stays with `(` when the list expands.
- A standalone comment between entries attaches to the following entry.
- A standalone comment guarding standalone punctuation aligns with that punctuation and precedes it on a separate line. Use the punctuation baseline required by its owning syntax contract, not an arbitrary syntax parent's indentation: [parameter-list commas](syntax/parameter-list.md#comma-line-placement-and-barriers) use parameter indentation; [method semicolons](syntax/method-declaration.md#semicolon) and [constructor semicolons](syntax/constructor-declaration.md) use the first header token's baseline. Preserve comment/token order and code-line separation; a following entry starts on the next line where the owning expanded-list shape requires it. This rule does not enable formatting of other punctuation or establish new baselines.
- A leading comment precedes its following construct: when the comment's final line also contains that construct's first token, place the construct below the comment at its indentation baseline. This is a common comment-placement rule, independent of the construct's multiline classification. Preserve comment text and existing exterior gaps.
- A same-line trailing comment remains attached to its owning token or preceding entry, including the last entry, and stays beside it during formatting.
- At owned boundaries, preserve the horizontal whitespace before a same-line trailing comment, including after an opening delimiter. Spacing alone does not trigger a fix.
- A standalone comment after the last entry attaches to the closing token.
- A comment reattached to the closing token is placed on its own line immediately before the closing delimiter.
- Comments use the indentation of the block they attach to.

Comments and blank lines do not themselves introduce indentation levels. Apply [standalone comment indentation](foundation.md#standalone-comment-indentation) at owned boundaries; same-line trailing comments attached to code retain exact interior bytes. Apply the shared structural-gap rules around comments. Standalone comments inside a method- or constructor-body block remain at statement indentation, including before its closing brace.

## Examples

### Standalone comment guarding a method semicolon

Before:

```csharp
class C
{
    string M()
        => // expression
            string.Empty
            /* terminator */ ;
}
```

After:

```csharp
class C
{
    string M()
        => // expression
            string.Empty
    /* terminator */
    ;
}
```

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

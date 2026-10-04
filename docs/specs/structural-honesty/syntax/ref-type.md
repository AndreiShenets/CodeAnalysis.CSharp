# RefTypeSyntax In Method Return Types

## Syntax Kind And Owned Layout

`SyntaxKind.RefType` (`RefTypeSyntax`), limited to the direct return type of a `MethodDeclarationSyntax` with a block or expression body.

The method owns placement of the whole return-type child, including the start of `ref`. The ref type owns the boundaries before its optional `readonly` token and its direct underlying type node. The underlying type's interior remains delegated. Other ref-type hosts and semicolon-only method headers are outside this slice.

Binding shared rules: [foundation](../foundation.md), [leading parts and comments](../attachment-and-delimiters.md), [method header context](method-declaration.md), and [test contract](../test-contract.md).

## Accepted Layouts And Triggers

- Preserve authored code-line boundaries between `ref`, `readonly`, and the underlying type, even when the whole header fits inline.
- Preserve horizontal whitespace when parts remain on the same line. Inline spacing alone is not a trigger.
- Incorrect owned continuation indentation, structural blank lines, configured EOLs, and comment placement require correction.
- No additional width-driven splits inside the ref type are specified by this slice. Method width processing moves the return-type child through its method-owned boundary; it does not invent splits between these tokens.

## Canonical Boundaries

- A separately placed `readonly` or underlying type starts at ordinary method-header continuation indentation: one level below the first header token. It does not add a level to a separately placed `ref` or `readonly`.
- The initial `ref` retains the method-owned return-type placement. If `ref` is the first header token, it stays at the declaration baseline; later ref-type continuations still use the ordinary header continuation level.
- Remove structural blank/whitespace-only lines at the two owned boundaries, retaining a break between previously separated code parts.
- Preserve the underlying type's interior bytes, including generic/tuple/array/nullable syntax, comments, and authored interior breaks.
- Preserve comment/directive order and same-line spacing. Standalone comments accompany the following direct part at its continuation indentation, applying [standalone comment indentation](../foundation.md#standalone-comment-indentation) at ref-type-owned boundaries. Apply shared leading-comment placement without joining code. Code-attached trailing comments retain exact interiors; directive contents remain unchanged.
- Normalize owned EOLs when configured. Remove trailing whitespace on lines broken by the formatter.

## Delegated And Excluded Behavior

- Method modifiers, name, lists, constraints, body, and semicolon.
- Underlying type interiors and other ref-type hosts.
- Whole-subtree indentation shifts, inline-spacing normalization, code-line joins, and ref-type-internal width fallbacks.

## Test Contract

Applies full global matrix: Yes. Accepted/no-diagnostic, diagnostic+fix, idempotence, and framework-backed compilation safety always apply. Trivia, configuration, nested/delegated types, unsupported hosts, directives, and comment placement all apply.

Cover `ref` and `ref readonly`, inline and individually separated parts, a return type starting on the header's first line or a continuation, flat rather than accumulated indentation, and both method body forms. Cover zero/one/multiple structural blank lines, tabs versus equal-length spaces, configured/inferred LF/CRLF/CR, horizontal-spacing preservation, unchanged underlying type interiors, and shared standalone comment indentation at owned boundaries. Exercise active and disabled directive branches without changing disabled text.

## Examples

### Ref-type continuations share the ordinary header indentation

Before:

```csharp
class C
{
    public

ref
 readonly
  int M() { throw new System.Exception(); }
}
```

After (method placement and ref-type boundaries only):

```csharp
class C
{
    public
        ref
        readonly
        int M()
    { throw new System.Exception(); }
}
```

### An authored return-type break is not joined

Before:

```csharp
class C
{
    public
ref
 readonly int M() { throw new System.Exception(); }
}
```

After (method placement and ref-type boundaries only):

```csharp
class C
{
    public
        ref
        readonly int M()
    { throw new System.Exception(); }
}
```

The block interior is unchanged by these operations; its separate formatter owns statement and closing-brace placement.

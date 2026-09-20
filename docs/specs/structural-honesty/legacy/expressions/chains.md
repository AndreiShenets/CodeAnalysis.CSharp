> **Status: previous iteration — not a source of truth.** This file is inherited from the earlier family-based specs. Use it for ideas and examples to consider; binding rules for this iteration live in [`../../syntax/`](../../syntax/) and the shared rules in [`../../index.md`](../../index.md).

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
- the line exceeds 80 characters and the chain contains at least three hops
- any part of the chain is already on another line, including an attached or nested block
- a child block in the chain becomes multiline during formatting
- indentation, line-ending, or comment-placement normalization is required

The chain expansion threshold of 80 characters is separate from `max_line_length`. Hop count alone does not require expansion, and a line of exactly 80 characters does not exceed the chain expansion threshold.

Measure the whole source line from its beginning, including leading whitespace and any declaration, assignment, or other text before the chain. A 70-character three-hop chain on a 95-character source line therefore triggers expansion.

These triggers supersede the earlier unconditional three-hop expansion rule. Chain examples inherited by other family specs still need review against these triggers.

For an otherwise single-line chain with `max_line_length = 120` and no other formatting trigger:

| Line length | Hop count | Outcome |
| --- | --- | --- |
| 75 | 5 | Allow inline |
| 80 | 3 | Allow inline |
| 95 | 2 | Allow inline |
| 95 | 3 | Expand the chain |
| 125 | 2 | Apply the overall maximum-line-length rule |

`.`, `?.`, and `!.` count equally as hops. Plain `[]` does not count as a hop by itself.

The initial call's member access counts toward the hop threshold even when the initial call stays together. For example, `Enumerable.Range(1, 10).Where(IsValid).ToList()` contains three hops: `.Range`, `.Where`, and `.ToList`.

Count only accesses belonging structurally to the chain being evaluated. In `source.Select(item => item.Customer.Name).ToList()`, the outer chain has two hops (`.Select` and `.ToList`), and the nested chain has two hops (`.Customer` and `.Name`). The nested hops do not contribute to the outer chain's threshold; if the nested expression becomes multiline, the containing chain must still expand. Dots in comments or string contents are not chain hops.

## Canonical Shape

- Chains are host-anchored by their parent construct.
- Once multiline, the receiver or a single-line initial call starts on the anchored body line.
- Each continued hop appears on its own continuation line.
- `.`, `?.`, and `!.` lead their continuation lines and use the same indentation. Keep `?.` and `!.` together as visual units rather than leaving `?` or `!` on the preceding line.
- Once any part of the chain is multiline, expand the whole chain. The initial call may remain together if that part is single-line; subsequent hops each occupy their own continuation line.
- If the initial call is itself multiline, the single-line initial-call exception no longer applies, and its member access follows the normal leading-hop layout.
- `(...)`, `[...]`, and `{...}` blocks remain attached to the identifier or expression they belong to.
- If a multiline invocation appears in the middle of a chain, the next hop starts on a new continuation line after the closing `)`.

## Examples

### Single-line initial call

The initial call may remain together while the rest of the chain is expanded:

```csharp
var result =
    Enumerable.Range(1, 10)
        .Where(IsValid)
        .Select(GetName)
        .ToList();
```

This is an accepted layout, not a requirement to join an initial call that is already split.

### Already-multiline chain

The existing line break requires the whole chain to expand even though its single-line form would be shorter than 80 characters.

Before:

```csharp
class C
{
    void M()
    {
        var value = service.GetClient()
            .GetRepository().GetValue();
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

### Leading null-forgiving hop

Before:

```csharp
class C
{
    void M(Service? service)
    {
        var value = service!
            .GetClient().GetRepository().GetValue();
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
- combined line-length and hop-count triggering, including the 80-character boundary and two-hop versus three-hop cases
- short single-line chains with more than two hops remaining inline
- expansion of the entire chain when any part is already multiline
- acceptance of a single-line initial call within a multiline chain
- counting the initial call's member access toward the hop threshold regardless of its layout
- independent hop counts for chains nested inside arguments, including lambda bodies
- comment and string contents containing dots without affecting hop counts
- normal leading-hop layout when the initial call itself is multiline
- expansion caused by a multiline argument or another nested block
- leading `?.` and `!.` placement, including input split between `?` or `!` and `.`
- `.` / `?.` / `!.` / `->` continuation shapes
- chained attached `[...]` and `?[]` blocks
- split identifier-plus-block chain forms

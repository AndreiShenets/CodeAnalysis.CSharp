# GenericNameSyntax

Retained unmigrated attachment requirements under [#242](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/242), with remaining discussion in [#77](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/77). The [architecture reference](../../../../.agents/skills/formatter-workflow/references/architecture.md#ownership) governs implementation; cooperation requirements do not authorize parent-driven child formatting.

## Syntax Kind And Owned Layout

`SyntaxKind.GenericName` (`GenericNameSyntax`) has an `Identifier` token and a direct `TypeArgumentList` child. Apply this contract to generic type and generic method names in every valid ordinary-code context, including through otherwise unformatted parents. Preserve using-directive and documentation interiors under the [type-argument protected-context rules](type-argument-list.md#syntax-kind-and-owned-layout).

| Component / boundary | Owner |
| --- | --- |
| Whole generic-name start | Enclosing owner |
| `Identifier` / `TypeArgumentList.LessThanToken` start | Generic name |
| Type-argument-list interior, entries, separators, closer | [Type-argument list](type-argument-list.md) |
| Following exterior code, including argument `(` or qualified-name dot | Enclosing owner |

Shared rules: [foundation](../foundation.md), [attachment and delimiters](../attachment-and-delimiters.md), and [test contract](../test-contract.md). Generic-name operations do not rewrite the identifier's contents or list interiors.

## Attachment And Baselines

Join a separated identifier / `<` boundary with **no space** when it contains only whitespace/EOLs, including structural blank lines. Apply [shared joining](../foundation.md#whitespace-only-boundary-joining) before multiline classification or width processing, and reapply after actual placement changes. Preserve already-inline spacing.

Let **N** be the generic name's expected structural starting level. An inline name shares the structural level of the code on its starting line; a line-leading name uses its enclosing owner's established level. Use structural context, not authored whitespace, identifier width, or a descendant closing-token line.

An attached `<` uses **N**. A detached opener protected by comments, directives, disabled text, or other non-whitespace trivia uses **N + 1**, including when the name already occupies a declaration continuation. This is an internal continuation of the generic name, not a flat declaration type-parameter component. The list formats its own entries and closer relative to that resulting opener level.

Correct owned indentation, structural gaps, configured EOLs, and comment placement. Preserve trailing comments with the identifier; standalone boundary comments precede the opener at its required baseline. Shared leading/trailing multiline-comment rules may require opener separation even when it currently shares a comment's final line. Guarding trivia adds no indentation level. Preserve directives and their terminating EOLs exactly, and preserve disabled text.

Neither width nor a multiline type-argument list introduces identifier/opener separation. No generic-name-owned width fallback exists; child width processing follows the [type-argument cooperation contract](type-argument-list.md#parent-cooperation-and-width-processing). Resolve actual attachment and child baselines before child decisions, and propagate actual shape changes to enclosing owners. Do not shift the list's descendant lines as a unit or preview enclosing layout.

## Test Contract

Apply the [global test contract](../test-contract.md), including its boundary matrix. All conditional categories apply.

- Generic type and method names in the type-argument host inventory; nested/qualified names and otherwise unformatted parents; exact protected using/documentation interiors.
- Whitespace-only identifier/opener joining, structural gaps, preserved already-inline spacing incidentally in structural cases, and all protective trivia classes.
- Attached N and protected-detached N + 1 baselines, including an already-continued declaration type and a nested generic entry. Distinguish whole-name placement from this owned boundary.
- Guarding comments with following code initially on their final line, comment-induced separation, exact directives/disabled text, and configuration at the owned boundary.
- Generic-name-only interior preservation and composed ordinary/omitted list normalization; joining removes a multiline trigger where applicable. No width-induced opener split; earlier parent width steps and one-fix reconciliation follow child cooperation.

## Examples

### Whitespace-only opener attachment

Generic-name-only result; field placement and the compact child interior remain unchanged.

Before:

```csharp
class C
{
    System.Tuple
        <int> value;
}
```

After:

```csharp
class C
{
    System.Tuple<int> value;
}
```

### Protected opener below a continued return type

Composed method/name result. The method has already placed its return-type start at level two; the generic name places the protected opener at level three. The `<int>` span remains single-line.

Before:

```csharp
class C
{
    public
        System.Tuple // result type
<int> M()
    { return null; }
}
```

After:

```csharp
class C
{
    public
        System.Tuple // result type
            <int> M()
    {
        return null;
    }
}
```

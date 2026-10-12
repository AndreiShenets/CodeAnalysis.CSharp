# LocalFunctionStatementSyntax

## Syntax Kind And Owned Layout

`SyntaxKind.LocalFunctionStatement` (`LocalFunctionStatementSyntax`): this contract specifies attribute-sequence exterior placement and its additional declaration-multiline trigger.

| Component / boundary | Ownership |
| --- | --- |
| Local-function start, including its first attribute when present | Containing block owns statement-start placement |
| Between declaration attribute lists and final list / first header token | Local function owns exterior placement under [attribute list](attribute-list.md#host-owned-exterior-placement) |
| Attribute-list interiors | Delegated to [attribute list](attribute-list.md#canonical-boundaries); local-function placement preserves interiors and order |
| Parameter-list and block interiors | Delegated to their respective syntax contracts |

## Attribute Placement

Apply [all-host exterior attribute placement](attribute-list.md#host-owned-exterior-placement) and the additional [method declaration-multiline trigger](method-declaration.md#attribute-placement), using the local function's statement-start baseline. Its first header token is its first modifier, or its return type when there are no modifiers. Observe the declaration from that token through its terminating `}` or `;`, excluding attributes and trailing trivia, to determine whether it is multiline. A required final-list / header break splits the entire attribute-list sequence.

The attribute-placement operation changes only inter-list and final-list / header boundaries. It preserves other header boundaries and body placement; independently supported [attribute lists](attribute-list.md), [parameter lists](parameter-list.md), and [blocks](block.md) follow their own contracts. Follow [attribute parent cooperation](attribute-list.md#parent-cooperation-and-width-processing), including baseline and shape reconciliation before width-only interior expansion. The containing block must not perform local-function-owned separation as part of moving a statement start.

Shared rules: [foundation](../foundation.md), [comments](../attachment-and-delimiters.md), and [test contract](../test-contract.md).

## Test Contract

Apply the [global test contract](../test-contract.md) and [attribute-list coverage](attribute-list.md#test-contract). All conditional categories apply to owned inter-list and attribute/header boundaries.

- Authored multiline parameters, body-only multiline declarations, and multiline shape introduced by delegated formatting.
- Static/async modifiers, expression bodies, nested local functions, and structural baselines established by containing blocks.
- Full-sequence splitting for multiline attribute contents, exterior width, and the additional declaration trigger; aligned list/header starts without a continuation level. Attributes remain excluded from declaration/header/body multiline classification.
- Attribute order/exterior grouping, local-function-owned interior preservation versus delegated normalization, comment/directive preservation, short entirely inline sequences with single-line declarations, and already-separated attributes.
- Kind-only attribute separation and composition with containing-block placement and delegated child formatting; separation must be stable in one fix.

## Example: Attribute Separation Only

The containing block has already placed the local-function start; the parameter list and block interior are already normalized. This operation separates the header from the attribute without relocating the body.

Before:

```csharp
class C
{
    void M()
    {
        [System.Obsolete] void Local(
            int value
        ) {
            System.Console.WriteLine(value);
        }
    }
}
```

After:

```csharp
class C
{
    void M()
    {
        [System.Obsolete]
        void Local(
            int value
        ) {
            System.Console.WriteLine(value);
        }
    }
}
```

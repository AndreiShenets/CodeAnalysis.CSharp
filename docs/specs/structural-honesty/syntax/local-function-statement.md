# LocalFunctionStatementSyntax

Retained attribute-exterior requirements under [#132](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/132), not a complete local-function contract. Apply the [architecture reference](../../../../.agents/skills/formatter-workflow/references/architecture.md#ownership); shared host cooperation does not authorize parent-driven child formatting.

## Syntax Kind And Owned Layout

`SyntaxKind.LocalFunctionStatement` (`LocalFunctionStatementSyntax`): this contract specifies attribute-sequence exterior placement under the shared all-host rules.

| Component / boundary | Ownership |
| --- | --- |
| Local-function start, including its first attribute when present | Containing block owns statement-start placement |
| Between declaration attribute lists and final list / first header token | Local function owns exterior placement under [retained host requirements](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/360#issuecomment-6636919265) |
| Attribute-list interiors | Delegated to the [attribute-list executable contract](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AttributeList/); local-function placement preserves interiors and order |
| Parameter-list and block interiors | Delegated to their respective syntax contracts |

## Attribute Placement

Apply [all-host exterior attribute placement](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/360#issuecomment-6636919265), including its host-multiline trigger, using the local function's statement-start baseline. The host-multiline span starts at its first modifier, or its return type without modifiers, and ends at its terminating `}` or `;`.

The attribute-placement operation changes only inter-list and final-list / header boundaries. It preserves other header boundaries and body placement; independently supported [attribute lists](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AttributeList/), [parameter lists](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ParameterList/), and [blocks](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/Block/) follow their own contracts. Follow [retained attribute host cooperation](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/360#issuecomment-6636919265), including baseline and shape reconciliation before width-only interior expansion. The containing block must not perform local-function-owned separation as part of moving a statement start.

Shared rules: [foundation](../foundation.md), [comments](../attachment-and-delimiters.md), and [test contract](../test-contract.md).

## Test Contract

Apply the [global test contract](../test-contract.md) and [retained attribute-host coverage obligations](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/360#issuecomment-6636919265). All conditional categories apply to owned inter-list and attribute/header boundaries.

- Authored multiline parameters, body-only multiline declarations, and multiline shape introduced by delegated formatting.
- Static/async modifiers, expression bodies, nested local functions, and structural baselines established by containing blocks.
- Full-sequence splitting for multiline attribute contents, exterior width, and multiline host contents; aligned list/header starts without a continuation level. Attributes remain excluded from declaration/header/body multiline classification.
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

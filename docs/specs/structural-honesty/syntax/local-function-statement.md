# LocalFunctionStatementSyntax

## Syntax Kind And Owned Layout

`SyntaxKind.LocalFunctionStatement` (`LocalFunctionStatementSyntax`): this contract specifies declaration-attribute / header separation and delegates constraint-section placement to its shared contract.

| Component / boundary | Ownership |
| --- | --- |
| Local-function start, including its first attribute when present | Containing block owns statement-start placement |
| Final declaration attribute list / first header token | Local function owns separation and header-start indentation |
| Attribute-list interiors | Delegated; separation preserves contents and order |
| Constraint-clause starts | Local-function-owned under [constraint sections](../constraint-sections.md); clause interiors follow their own contract |
| Parameter-list and block interiors | Delegated to their respective syntax contracts |

## Attribute Placement

Apply the [method attribute-placement rule](method-declaration.md#attribute-placement), using the local function's statement-start baseline. Its first header token is its first modifier, or its return type when there are no modifiers. Observe the declaration through its terminating `}` or `;`, excluding attributes and trailing trivia, to determine whether it is multiline.

The attribute-placement operation changes only the final attribute-list / header boundary. Shared [constraint-section placement](../constraint-sections.md) changes only clause-start boundaries. Preserve other header boundaries and body placement; independently supported [parameter lists](parameter-list.md) and [blocks](block.md) follow their own contracts. The containing block must not perform this local-function-owned separation as part of moving a statement start.

Shared rules: [foundation](../foundation.md), [comments](../attachment-and-delimiters.md), and [test contract](../test-contract.md).

## Test Contract

Apply the [global test contract](../test-contract.md). All conditional categories apply to the owned attribute/header boundary.

- Authored multiline parameters, body-only multiline declarations, and multiline shape introduced by delegated formatting.
- Static/async modifiers, expression bodies, nested local functions, and structural baselines established by containing blocks.
- Attribute order/interiors/grouping, comment/directive preservation, single-line declarations, and already-separated attributes.
- Kind-only attribute separation and composition with containing-block placement and delegated child formatting; separation must be stable in one fix.
- Shared constraint-section coverage and attribute separation after section expansion, preserving local-function body placement.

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

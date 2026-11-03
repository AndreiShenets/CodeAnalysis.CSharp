# InvocationExpressionSyntax

## Supplied-Type-Argument Cooperation

This contract specifies child scheduling for `InvocationExpressionSyntax.Expression` and `.ArgumentList` when the invoked expression contains supplied type arguments. It applies to direct, member-access, and conditional-access generic invocations. Expression and argument interiors remain with their respective owners; exterior placement follows the enclosing owner.

Apply [type-argument cooperation](type-argument-list.md#parent-cooperation-and-width-processing): normalize required child layouts first, then request the direct [argument list's](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ArgumentList/WidthTests.cs) eligible width operation before width-only type-argument expansion in `Expression`. Reconcile actual changes and remeasure before proceeding through the expression's direct-owner path. A sufficient argument split leaves type arguments compact. Empty argument lists supply no width-chopping step.

This scheduling applies even without broader invocation formatting. It does not introduce expression/`(` joining, invocation movement, chain expansion, or edits inside the callee. Required generic-name joining remains [generic-name-owned](generic-name.md). Current full-line measurement, stopping, configured indentation, and trivia preservation follow the referenced child and shared contracts. Independent discovery must respect the same order and reach a stable result in one fix.

## Test Contract

Apply the [global test contract](../test-contract.md). All conditional categories apply to this scheduling and its child boundaries.

- Direct, member-access, and conditional-access generic calls; compact and already-multiline type/value lists; empty value lists; nested generics and calls inside arguments.
- Value-argument expansion that suffices, continued type-argument expansion when necessary, full-line prefixes/suffixes, and unavoidable overlength.
- Required child normalization and protected boundaries before width; actual baseline/shape reconciliation; unchanged invocation-owned exterior boundaries when no other contract authorizes movement or joining; one-fix composition.

## Example

At `max_line_length = 40`, the composed child result chops value arguments first. Invocation and statement starts are already placed.

Before:

```csharp
using System.Linq;

class C
{
    void M()
    {
        Enumerable.Repeat<string>("value", 10);
    }
}
```

After:

```csharp
using System.Linq;

class C
{
    void M()
    {
        Enumerable.Repeat<string>(
            "value",
            10
        );
    }
}
```

# ObjectCreationExpressionSyntax

## Supplied-Type-Argument Cooperation

This contract specifies child scheduling for explicit `ObjectCreationExpressionSyntax.Type` and `.ArgumentList` when the type contains supplied type arguments. Type, argument, and initializer interiors remain delegated; outer placement follows the enclosing owner.

Apply [type-argument cooperation](type-argument-list.md#parent-cooperation-and-width-processing): normalize required child layouts, then request the present direct [argument list's](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ArgumentList/WidthTests.cs) eligible width operation before width-only type-argument expansion in `Type`. Reconcile actual changes and remeasure before requesting type processing through its direct owners. A sufficient argument split leaves type arguments compact. Empty or omitted argument lists supply no width-chopping step; never introduce an omitted list.

This scheduling applies without broader creation formatting. It does not introduce breaks or joins at `new`/type, type/`(`, or initializer boundaries, nor type-name splits or initializer transformations. Required identifier/`<` joining remains [generic-name-owned](generic-name.md). Apply the referenced shared width, stopping, trivia, and configuration rules. Independent discovery respects the same order; composed formatting stabilizes in one fix.

## Test Contract

Apply the [global test contract](../test-contract.md). All conditional categories apply to this scheduling and its child boundaries.

- Simple, qualified, and nested generic creation types; empty/nonempty/omitted argument lists; valid creation with an initializer and without an argument list.
- Argument chopping that suffices and remaining width that requires type-argument chopping; already-multiline child normalization; full-line suffix/initializer pressure and unavoidable overlength.
- Preserve outer starts, `new`/type and type/opener boundaries, and delegated initializer interiors; actual child baseline reconciliation, protected trivia, independent discovery, and one-fix composition.

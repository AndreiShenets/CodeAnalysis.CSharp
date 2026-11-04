# TypeArgumentListSyntax

Retained unmigrated requirements, owned by [#242](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/242). The [architecture reference](../../../../.agents/skills/formatter-workflow/references/architecture.md#ownership) governs implementation: historical child requests below preserve required behavioral ordering, not permission for parent extensions to invoke child formatters. Resolve concrete conflicts in the owning issue before implementation.

## Syntax Kind And Owned Layout

`SyntaxKind.TypeArgumentList` (`TypeArgumentListSyntax`) formats supplied type arguments, not declaration type parameters. Apply the [all-host default](../foundation.md#all-host-default) to every valid occurrence outside the protected contexts below.

| Component / boundary | Owner |
| --- | --- |
| Generic identifier / `LessThanToken` start | [Generic name](generic-name.md) |
| After `LessThanToken` / first `Arguments` entry | Type-argument list |
| Each direct `TypeSyntax` entry | List-owned start; complete type interior delegated |
| Entry / comma and comma / next entry | List-owned boundaries and trivia |
| Last entry / `GreaterThanToken`, including closer placement | Type-argument list |
| Following `(`, `.`, `?`, array suffix, declaration identifier, or other exterior code | Respective enclosing owner |

In ordinary code the direct parent is `GenericNameSyntax`. Enclosing uses do not become direct parents of this list. Nested generic types contain independently owned lists, with a type/generic-name owner between an outer list and an inner list.

Documentation interiors remain exact under [documentation preservation](../foundation.md#comments-and-directives), including generic names and `ExtensionMemberCrefSyntax.TypeArgumentList` in `cref`. Cref delimiter spelling does not enable ordinary-code formatting there. The [using-directive exclusion](../exclusions.md#using-directives) also protects descendant generic names and type-argument lists.

Shared rules: [foundation](../foundation.md), [attachment and delimiters](../attachment-and-delimiters.md), and [test contract](../test-contract.md). Source must compile under the same language version and options before and after formatting.

## Baselines And Ordinary List Profile

Let **B** be the expected structural level of `<`, supplied by [generic-name attachment](generic-name.md#attachment-and-baselines). Entries and standalone commas use **B + 1**; `>` uses **B**. Recalculate these offsets after actual parent movement or joining. Neither authored whitespace, the horizontal delimiter column, nor a descendant's closing-token line establishes B. Moving an entry changes its start only, never its descendant lines as a unit.

For lists containing supplied types, inherit the type-parameter list's reviewed [multiline shape, canonical interior boundaries, and comment/directive profile](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterList/LayoutTests.cs), substituting type arguments for type parameters. Shared preservation, boundary joining, and structural gaps remain defined by the [common rules](../../../../.agents/skills/formatter-workflow/references/common-rules.md). Apply these differences:

- Opener attachment belongs to the generic-name contract; preserving a detached declaration type-parameter opener does not apply here.
- Width follows this contract's processing order, not the declaration type-parameter final-fallback precondition.
- Entry interiors are complete type syntax, including qualified/nested generic names, arrays, nullable/ref/pointer/tuple/function-pointer forms where valid. The list operation preserves those interiors; independently supported descendants normalize through their owners.
- Omitted-only lists follow the separate profile below.

The physical span from `<` through `>` determines multiline shape. Breaks inside entries, comments, or other trivia count. A multiline ordinary list is chopped even with one entry; preserve that multiline shape when it would fit inline. Neither entry count, opener detachment alone, nor multiline exterior content chops a fitting single-line list. Correct owned indentation, gaps, comments, and EOLs independently of width; inline space counts are not triggers.

## Omitted-Only Lists

An omitted-only list has only `OmittedTypeArgumentSyntax` entries, as in `typeof(Dictionary<,>)`, nested unbound generic types, or `nameof(G<>)` where the language version permits it. These are valid zero-width entries, not missing syntax or an ordinary empty list. Preserve arity and all punctuation.

1. A compact list never expands for width alone, including when its full line remains overlong.
2. If a multiline list's entire delimiter interior contains only omitted entries, comma tokens, whitespace, and EOLs, collapse it before multiline classification and width processing. Join separated interior token boundaries with no space under the shared whitespace-only joining mechanism; preserve spacing at boundaries already inline. This applies to `<>` as well as lists with commas.
3. Any comment, directive, disabled text, or other protective trivia anywhere in the interior prevents the whole-list collapse. Do not partially collapse that interior. A protected single-line list stays inline unless a shared comment-placement rule requires separation.
4. A protected multiline list places each comma on its own line at B + 1 and `>` on its own line at B. Omitted entries introduce no content or blank lines. Remove structural gaps; preserve token/comment order, directive text and terminating EOLs, and disabled text.
5. Preserve opener-attached trailing comments. Standalone comments before a comma align with that comma at B + 1; comments after the final comma, or in a comma-free list, before `>` also use B + 1 under the common list-closer rule, while `>` stays at B. Trailing comments remain with their preceding token. Apply shared comment-placement and standalone-comment-indentation rules.

The list owns interior collapse only. Generic-name-owned opener joining is a separate operation with its own boundary guard; a protected interior does not protect an otherwise whitespace-only identifier / `<` boundary.

## Parent Cooperation And Width Processing

Apply the following equally to independent discovery and parent-requested formatting:

1. Apply available parent-owned placement and required joins, including generic-name attachment and omitted-list collapse. Normalize already-triggered child layouts through their owners. Reconcile actual shape changes, required parent placement, joins, and structural baselines before width-only decisions.
2. Complete the enclosing owners' available eligible width steps before descendant type-argument width checks. Methods retain their existing header/body sequence, including whole-return-type movement. Classes retain their existing body/header/base-list sequence, including whole-base-list placement and entry chopping. Preserve earlier breaks after later child changes.
3. In [invocations](#invocation-cooperation), [explicit object creation](#object-creation-cooperation), and primary-base calls ([reviewed attachment/argument-width tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/PrimaryConstructorBaseType/), broader cooperation retained under [#269](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/269)), a following value-argument list gets its eligible width step before type arguments in the invoked expression or creation/base type. Reconcile and remeasure after argument chopping; a sufficient argument split leaves type arguments compact.
4. For a still-single-line ordinary list whose relevant current full line remains overlong, chop the outer list before width-only expansion of lists nested in its entries. Place entries, reconcile required changes, then reconsider nested lists in their actual new context. An already-multiline inner list still requires outer multiline normalization before width processing.
5. Stop optional breaks when the affected lines fit. Once permitted owned transformations are exhausted, preserve unavoidable overlength without repeated diagnostics or ineffective fixes. Composed formatting must stabilize in one fix.

Measure current full source lines intersecting `<` through `>`, including current prefixes, suffixes, comments, and preserved whitespace under the [shared width convention](../foundation.md#trigger-model). Equality fits. Declaration-owned decisions retain their declaration measurement bounds. Overlength moved onto unrelated lines must not expand this list.

An unspecified or unimplemented enclosing formatter does not gate list normalization or independent width chopping: use the current layout after available operations. Do not preview or simulate missing parent movement, introduce type-name/dot splits, or add uncontracted joining. The explicitly excluded contexts remain protected.

### Owner-to-owner cooperation

Requests follow direct syntax properties: declaration to return type or base list; base list to entry; entry to type; type wrappers/qualified names to their direct type/name children; generic name to `TypeArgumentList`; list to its direct entries. Invocation and creation owners schedule their direct argument list before width-only processing of their expression/type child. The list never inspects a sibling argument list or invokes ancestor formatting itself.

This retains the requirement for placement/width context and reconciliation of actual child results through intervening owners even when those owners have no other layout transformations. Historical child requests are not implementation permission: ordinary traversal invokes child formatting under the architecture. No descendant previews, descendant-interior edits, or unrelated boundaries are authorized. Required normalization may propagate multiline shape upward before optional width processing proceeds downward.

## Invocation Cooperation

This contract specifies child scheduling for `InvocationExpressionSyntax.Expression` and `.ArgumentList` when the invoked expression contains supplied type arguments. It applies to direct, member-access, and conditional-access generic invocations. Expression and argument interiors remain with their respective owners; exterior placement follows the enclosing owner.

Apply [type-argument cooperation](#parent-cooperation-and-width-processing): normalize required child layouts first, then request the direct [argument list's](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ArgumentList/WidthTests.cs) eligible width operation before width-only type-argument expansion in `Expression`. Reconcile actual changes and remeasure before proceeding through the expression's direct-owner path. A sufficient argument split leaves type arguments compact. Empty argument lists supply no width-chopping step.

This scheduling applies even without broader invocation formatting. It does not introduce expression/`(` joining, invocation movement, chain expansion, or edits inside the callee. Required generic-name joining remains [generic-name-owned](generic-name.md). Current full-line measurement, stopping, configured indentation, and trivia preservation follow the referenced child and shared contracts. Independent discovery must respect the same order and reach a stable result in one fix.

Broader invocation behavior remains [#109](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/109); this retained cooperation is part of #242, not a complete invocation contract.

### Invocation Coverage

Apply the [global test contract](../test-contract.md). All conditional categories apply to this scheduling and its child boundaries.

- Direct, member-access, and conditional-access generic calls; compact and already-multiline type/value lists; empty value lists; nested generics and calls inside arguments.
- Value-argument expansion that suffices, continued type-argument expansion when necessary, full-line prefixes/suffixes, and unavoidable overlength.
- Required child normalization and protected boundaries before width; actual baseline/shape reconciliation; unchanged invocation-owned exterior boundaries when no other contract authorizes movement or joining; one-fix composition.

### Invocation Example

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

## Object Creation Cooperation

This contract specifies child scheduling for explicit `ObjectCreationExpressionSyntax.Type` and `.ArgumentList` when the type contains supplied type arguments. Type, argument, and initializer interiors remain delegated; outer placement follows the enclosing owner.

Apply [type-argument cooperation](#parent-cooperation-and-width-processing): normalize required child layouts, then request the present direct [argument list's](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ArgumentList/WidthTests.cs) eligible width operation before width-only type-argument expansion in `Type`. Reconcile actual changes and remeasure before requesting type processing through its direct owners. A sufficient argument split leaves type arguments compact. Empty or omitted argument lists supply no width-chopping step; never introduce an omitted list.

This scheduling applies without broader creation formatting. It does not introduce breaks or joins at `new`/type, type/`(`, or initializer boundaries, nor type-name splits or initializer transformations. Required identifier/`<` joining remains [generic-name-owned](generic-name.md). Apply the referenced shared width, stopping, trivia, and configuration rules. Independent discovery respects the same order; composed formatting stabilizes in one fix.

Broader creation behavior remains [#134](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/134); this retained cooperation is part of #242, not a complete creation contract.

### Object Creation Coverage

Apply the [global test contract](../test-contract.md). All conditional categories apply to this scheduling and its child boundaries.

- Simple, qualified, and nested generic creation types; empty/nonempty/omitted argument lists; valid creation with an initializer and without an argument list.
- Argument chopping that suffices and remaining width that requires type-argument chopping; already-multiline child normalization; full-line suffix/initializer pressure and unavoidable overlength.
- Preserve outer starts, `new`/type and type/opener boundaries, and delegated initializer interiors; actual child baseline reconciliation, protected trivia, independent discovery, and one-fix composition.

## Test Contract

Apply the [global test contract](../test-contract.md), including its boundary matrix. All conditional categories apply. Require one-fix composition and second-pass stability.

- Cover valid enclosing-use families: bases and primary bases; member/local/delegate/lambda return types; fields, locals, events, properties, indexers, parameters and extension receivers; constraints and explicit-interface names; generic invocation/method-group/conditional-access names; object/array/stack allocation; casts, type operations, patterns, loop/catch/query/declaration-expression types; generic attributes; nested and qualified/alias-qualified types and type wrappers. Keep direct-parent versus enclosing-host ownership explicit; use compiling representatives and relevant language versions.
- Ordinary one/multiple-entry lists, partial chopping, short inline lists, nested multiline entries, physical-span triggers inside comments and type interiors, and no count-only or exterior-multiline trigger.
- Attached/joined/protected-detached openers, continued names, nested entry baselines, standalone commas, all inherited comment positions and structural gaps, and exact delegated interiors in kind-only cases.
- Omitted-only `<>`, `<,>`, and higher arity; `typeof`, supported unbound `nameof`, and nested unbound names. Cover whitespace-only collapse, whole-interior protection, protected compact/multiline forms, each comment position, directives/disabled text, no phantom entry lines, and no width expansion.
- Outer width chopping that makes an inner list fit, continued inner chopping when necessary, and already-multiline inner normalization before outer width checks. Verify actual changed baselines without subtree shifts.
- Earlier method/class/base steps that suffice, value arguments before supplied type arguments in every contracted call context, empty/omitted value-list steps skipped, and type-argument expansion when earlier steps do not suffice. Reconcile joins, attributes, constraints, bodies, and parent/list placement after actual changes.
- Independent discovery through unformatted hosts, current full-line prefix/suffix pressure, excluded using and documentation interiors, unavoidable width, and the distinction between kind-only and composed results.

## Examples

### Ordinary list boundaries with parent placement established

List-only result; the base-list and class boundaries are already placed.

Before:

```csharp
class C
    : System.Collections.Generic.Dictionary<int,
string>
{ }
```

After:

```csharp
class C
    : System.Collections.Generic.Dictionary<
        int,
        string
    >
{ }
```

### Class/base/list composition

Composed class, base-list, and type-argument result. The multiline base type requires class-owned base separation; the list uses that actual baseline rather than compensating for absent parent placement.

Before:

```csharp
class C : System.Collections.Generic.Dictionary<
int,
         string>
{ }
```

After:

```csharp
class C
    : System.Collections.Generic.Dictionary<
        int,
        string
    >
{ }
```

### Independent width chopping through an unformatted field

List-only result at `max_line_length = 40`; the field's boundaries remain unchanged.

Before:

```csharp
using System.Collections.Generic;

class C
{
    Dictionary<int, string> descriptiveFieldName;
}
```

After:

```csharp
using System.Collections.Generic;

class C
{
    Dictionary<
        int,
        string
    > descriptiveFieldName;
}
```

### Outer width chopping leaves the inner list compact

Composed list result at `max_line_length = 40`; field placement remains unchanged.

Before:

```csharp
using System;
using System.Collections.Generic;

class C
{
    Dictionary<int, Tuple<string, long>> value;
}
```

After:

```csharp
using System;
using System.Collections.Generic;

class C
{
    Dictionary<
        int,
        Tuple<string, long>
    > value;
}
```

### Collapse an unprotected omitted-only interior

List-only result; the field and `typeof` boundaries remain unchanged.

Before:

```csharp
using System;

class C
{
    Type type = typeof(Tuple<
        ,
        ,
    >);
}
```

After:

```csharp
using System;

class C
{
    Type type = typeof(Tuple<,,>);
}
```

### A comment protects the complete omitted-only interior

List-only result. The inline generic name shares the field line's structural baseline; `typeof` introduces no additional level here.

Before:

```csharp
using System;

class C
{
    Type type = typeof(Tuple<, // slot
,>);
}
```

After:

```csharp
using System;

class C
{
    Type type = typeof(Tuple<
        , // slot
        ,
    >);
}
```

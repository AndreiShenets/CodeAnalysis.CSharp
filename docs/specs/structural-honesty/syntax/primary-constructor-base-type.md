# PrimaryConstructorBaseTypeSyntax

## Syntax Kind And Owned Layout

`SyntaxKind.PrimaryConstructorBaseType` (`PrimaryConstructorBaseTypeSyntax`): identical internal rules apply in every valid class and record-class occurrence under the [all-host default](../foundation.md#all-host-default).

| Component / boundary | Ownership |
| --- | --- |
| Whole-entry start | [Base-list tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/BaseList/) |
| `Type` interior | Delegated to its type owner |
| `Type` / `ArgumentList` opener `(` | Primary-base-owned joining, separation, indentation, and trivia |
| Argument-list interior, separators, and closer | [ArgumentList tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ArgumentList/) |
| Following base-list comma or exterior code | Base list or exterior owner |

`Type` and `ArgumentList` are direct children. Each owner changes only its boundaries; moving the entry or opener never shifts descendant lines as a unit. Shared rules: [foundation](../foundation.md), [attachment and delimiters](../attachment-and-delimiters.md), and [test contract](../test-contract.md).

## Joining, Baselines, And Triggers

Apply [whitespace-only joining](../foundation.md#whitespace-only-boundary-joining) at a separated type / argument-opener boundary with **no space**, before shape and width calculations. Preserve already-inline spacing. Reapply joining after required movement; comments, directives, disabled text, and other non-whitespace trivia prevent the join under the [guarded-boundary rules](../attachment-and-delimiters.md#guarded-boundaries).

Let **E** be the base-list-established structural start level of this entry's type. An attached opener uses **E**, including when the type's last token occupies a continuation inside its delegated interior. A protected detached opener uses **E + 1**, the ordinary continuation below the primary-base entry. This is not the constructor initializer's special flat component baseline. Use structural levels, not the opener's column or authored whitespace. Recalculate the argument-list baseline after joining or entry movement; argument starts and closer placement remain list-owned.

Correct owned indentation, structural gaps, configured EOLs, and comment placement. Remove blank/whitespace-only boundary lines without joining protected code. Same-line trailing comments remain with the type; standalone boundary comments precede the opener at its required level. Apply shared standalone-comment indentation and exact directive/disabled-text preservation. Argument-opener trailing comments and all list-interior comments belong to the argument list.

Do not introduce a type/opener split for width or a count trigger. The primary-base operation does not split delegated type names or generic syntax; independently supported type children follow their own contracts. Only the argument list's own triggers or an eligible width request require argument chopping. A multiline preceding header, multiline base list, multiple base entries, or a protected detached opener alone does not chop a fitting single-line argument list: its opening-through-closing-parenthesis span controls its multiline classification.

## Parent Cooperation And Width

Apply the class cooperation below equally to record classes through their [reviewed executable contract](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/RecordDeclaration/); the corresponding declaration owns outer placement and requests.

1. Apply available parent placement and required joins. Normalize already-triggered argument-list layout through its owner; reconcile entry placement, opener attachment, and changed baselines before width decisions.
2. Complete earlier eligible parent width steps. Class cooperation beyond the approved [placement tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ClassDeclaration/) is tracked in [#230](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/230). The [base-list tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/BaseList/) govern the migrated list-owned scope; remaining primary-base/argument cooperation stays with [#269](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/269) and [#259](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/259), including requests through this entry owner. The class and base list must not reach through this node into argument-list interiors.
3. When that sequence reaches primary-base arguments and relevant current lines remain overlong, request nonempty argument-list chopping through the [ArgumentList width operation](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ArgumentList/WidthTests.cs). Class body/constraint processing, whole-base-list separation, and base-entry chopping precede this width step; class primary-parameter and later name/type-parameter fallbacks follow it under the class contract.
4. Reconcile actual child changes through the direct owners, including required base-list chopping and class placement. Remeasure before later fallbacks; stop width-driven changes when relevant lines fit. Required joins and normalization take precedence over speculative width breaks.

Argument-list width uses its existing full-line measurement and all-host contract; independent and parent-requested formatting resolve the same structural context. Preserve parent boundaries without simulating missing host work. Exhausted overlength does not authorize new type/name splits or repeated ineffective diagnostics. Composed formatting must settle in one fix.

For a generic base type, also apply [type-argument cooperation](type-argument-list.md#parent-cooperation-and-width-processing). Normalize required type/name/list layout through the direct `Type` owner, then reconcile entry and parent shape and reapply type/argument-opener joining before width decisions. Request eligible value-argument chopping before width-only supplied-type-argument chopping in `Type`; sufficient argument chopping leaves type arguments compact. Existing earlier eligible class/base steps retain priority. This is child scheduling, not entry-owned rewriting of generic interiors.

## Test Contract

Apply the [global test contract](../test-contract.md), including its boundary matrix. All conditional categories apply.

- Class and record-class occurrences; empty/nonempty arguments, one/multiple base entries, inline and separated entry starts, and fitting argument lists retained inside multiline headers/base lists. No count-only or exterior-multiline argument trigger.
- Whitespace-only type/opener joins before classification and width, including structural gaps; required child movement followed by joining and baseline reconciliation. Cover protected separation and mixed comments/directives at the boundary, including following code sharing a multiline comment's final line.
- Attached E and protected detached E + 1 openers, nested declarations and continued names, and delegated multiline type interiors. Compose list-relative indentation without adopting initializer-specific flat baselines or shifting descendants.
- A protected detached opener with its closer on the same line remains a compact fitting list. A separately authored multiline list follows the argument-list contract; empty-list behavior remains list-owned.
- Exact type and argument interiors in primary-base-only results, parent-owned entry starts and exterior boundaries preserved, and composed results with independent child normalization. Include generic-base type arguments through their own contract, value-argument-before-type-argument width order, and no entry-owned generic/type-name chopping.
- Direct-owner width requests, earlier parent steps that suffice, argument chopping before class primary parameters and final generic fallback, normalization before width, stable unavoidable overlength, and one-fix composition.

## Examples

### Join a whitespace-only type/opener boundary

Primary-base-only result; the parent-established entry and body starts are already placed. The argument list is compact before and after joining.

Before:

```csharp
class B(int value) { }
class C(int value)
    : B
        (value)
{ }
```

After:

```csharp
class B(int value) { }
class C(int value)
    : B(value)
{ }
```

### A protected detached opener uses ordinary continuation indentation

Primary-base-only result with parent-established entry/body placement. The opener and closer share one line; neither the guard nor the multiline base entry requires argument-list chopping.

Before:

```csharp
class B(int value) { }
class C(int value)
    : B // base arguments
(value)
{ }
```

After:

```csharp
class B(int value) { }
class C(int value)
    : B // base arguments
        (value)
{ }
```

### Composed base-entry and argument-list normalization

Class placement is already established. The base list chops its multiline sequence; the primary-base owner supplies attachment context; the argument list formats its own interior. The class primary-parameter list remains compact.

Before:

```csharp
interface IMarker { }
class B(int first, int second) { }
class C(int value)
    : B(value,
value), IMarker
{ }
```

After:

```csharp
interface IMarker { }
class B(int first, int second) { }
class C(int value)
    : B(
        value,
        value
    ),
    IMarker
{ }
```

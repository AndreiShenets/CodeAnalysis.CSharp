# BaseListSyntax

## Syntax Kind And Owned Layout

`SyntaxKind.BaseList` (`BaseListSyntax`): identical internal rules apply in every valid class, struct, interface, record-class, record-struct, and enum host under the [all-host default](../foundation.md#all-host-default). Apply the shared compiling-code safety boundary; an enum has exactly one valid integral-type entry.

| Component / boundary | Ownership |
| --- | --- |
| Preceding header / `:` | Declaration-owned start placement and boundary trivia |
| `:` / first `Types` entry | Base-list-owned joining, separation, indentation, and trivia |
| Each direct `Types` entry | Base-list-owned start; complete entry interior delegated |
| Entry / comma / next entry | Base-list-owned boundaries and trivia; authored comma separation preserved |
| After the final entry | Exterior owner, including constraints, body, terminator, and trailing trivia |

The colon is a leading part; the list has no closing delimiter. No closing-delimiter or closing-comment rule applies after its final entry. Simple base types retain their type interiors; [primary-constructor base types](primary-constructor-base-type.md) own their type/argument-list boundary. Moving an entry never shifts descendant lines as a unit.

Shared rules: [foundation](../foundation.md), [attachment and delimiters](../attachment-and-delimiters.md), and [test contract](../test-contract.md). Outer placement follows the approved [class](../../../../tests/CodeAnalysis.CSharp.Tests/SyntaxKinds/ClassDeclaration/) and [struct declaration tests](../../../../tests/CodeAnalysis.CSharp.Tests/SyntaxKinds/StructDeclaration/) and the separate [record-class](../../../../tests/CodeAnalysis.CSharp.Tests/SyntaxKinds/RecordDeclaration/) and [record-struct](record-struct-declaration.md) contracts. References to class cooperation below apply to those mapped hosts with their applicable components. Other hosts retain their parent-owned colon boundary unless their own contract authorizes movement; internal normalization must not simulate missing parent placement.

## Baselines And Leading-Part Placement

Let **D** be the enclosing declaration's structural baseline. Every separately placed colon, entry start, and standalone comma uses **D + 1**. Colon placement remains parent-owned. A first entry attached inline shares its colon's structural start baseline; an inline colon inherits the preceding header component's start baseline. Use structural levels, not token columns, authored whitespace, or a preceding child's closing-token line. Successive breaks do not accumulate indentation.

The parent supplies structural context, separation intent, and leading/trailing-colon state. Preserve authored leading and trailing positions. When parent placement introduces separation, use a leading colon by default. This does not authorize the list to change its own exterior start.

At a leading colon / separated first-entry boundary, apply [whitespace-only joining](../foundation.md#whitespace-only-boundary-joining) with **one space** before shape or width classification. A leading colon is separated from the preceding header code; a trailing colon shares that code's line. A trailing colon never joins a separated first entry. Preserve already-inline spacing. Reapply eligible joins after parent movement and reconcile entry baselines before further decisions. Protective trivia prevents joining under the [guarded-boundary rules](../attachment-and-delimiters.md#guarded-boundaries); a separated first entry still uses D + 1.

## Accepted Layouts And Triggers

Chop the complete direct-entry sequence when any condition holds after eligible joins:

- `Types` contains more than two entries.
- The colon and final entry's last token lie on different physical lines. Breaks inside entries or boundary comments count through that span, including a first entry separated after a trailing colon.
- Relevant width still exceeds the limit at the eligible base-entry chopping step after earlier parent steps.

Chopping retains the first entry beside a leading or inline colon when the boundary permits; every subsequent entry starts on its own line. A protected or trailing-colon-separated first entry remains separate. One or two fitting entries may remain together when the colon and all entries occupy one line, including one continuation line below the header. A multiline preceding header alone requires only the parent's prescribed placement, not internal entry chopping.

Count only direct `Types` entries. This threshold neither counts nested syntax nor propagates to arguments, primary parameters, or type parameters. Correct owned indentation, EOLs, structural gaps, and comment placement independently of chopping; inline spacing alone is not a violation.

## Canonical Boundaries And Trivia

- Preserve whether a comma shares its preceding entry's line or starts on a later line. Standalone commas use D + 1; in a chopped list, the next entry starts on a separate line. Do not join entry/comma or comma/entry boundaries.
- Remove structural blank and whitespace-only lines at colon/first-entry and inter-entry/comma boundaries, including around comments and directives. Retain code-line separation except at the eligible leading-colon join. Preserve delegated interiors, comment contents, and disabled text.
- Apply shared [comment ownership](../attachment-and-delimiters.md#comment-ownership) and [standalone-comment indentation](../foundation.md#standalone-comment-indentation). Same-line trailing comments stay with their colon, entry, or comma. Standalone comments precede the following separated entry or comma at D + 1; comments before the colon belong to the parent boundary. Multiline trailing comments place following code below their final line.
- Preserve directives and their terminating EOLs exactly under the [shared directive rules](../foundation.md#comments-and-directives). Directives add no indentation level and do not protect adjacent structural gaps automatically. Exterior trivia after the final entry remains with its exterior owner.

## Parent Cooperation And Width Processing

1. Apply eligible joins, available required parent placement, and required count/multiline normalization. Normalize children through their owners; reconcile actual child changes, parent placement, joins, and baselines before width decisions.
2. Complete earlier eligible parent width steps. In a class, body movement, constraint-section placement and right-to-left clause expansion, and whole-base-list separation precede width-only base-entry chopping. The class owns this sequence and all outer moves: use its approved [width tests](../../../../tests/CodeAnalysis.CSharp.Tests/SyntaxKinds/ClassDeclaration/WidthTests.cs) for migrated scope and [#230](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/230) for remaining cooperation.
3. If current relevant lines remain overlong, chop the whole base-entry sequence. Remeasure; stop width-driven breaks when the affected lines fit.
4. If primary-base arguments still require the next permitted width step, request it from the [primary-constructor base-type owner](primary-constructor-base-type.md#parent-cooperation-and-width), which delegates argument chopping to its direct argument list. The base list must not inspect or rewrite argument interiors. In classes this step precedes primary-parameter chopping and later name/type-parameter fallbacks.
5. Reconcile resulting required layout after each change. Preserve earlier breaks and unavoidable overlength when permitted transformations are exhausted; produce no ineffective fix or repeated diagnostic.

Measure current full lines intersecting the colon-through-final-entry span under the [shared width convention and declaration bounds](../foundation.md#trigger-model), including indentation, prefixes, suffixes, preserved spacing, and comments. Equality fits; unrelated overlong lines after parent movement do not trigger entry chopping. Contextual cooperation is limited to this measurement, supplied structural/placement context, and direct-owner requests. Independent and parent-requested normalization use the same rules; independent analysis must not invoke or preview parent formatting. Composed formatting must settle in one fix.

For generic base types, apply [type-argument cooperation](type-argument-list.md#parent-cooperation-and-width-processing) through each direct base entry's type/name owners. Required name attachment and list normalization can make the base list multiline and require its own chopping. Width-only supplied-type-argument expansion follows available eligible parent/base steps; primary-base value arguments retain priority over their type arguments. The base list never edits or previews type interiors, and every actual child change is reconciled with parent placement and baselines before remeasurement.

## Test Contract

Apply the [global test contract](../test-contract.md), including its boundary matrix. All conditional categories apply.

- Every valid host; one, two, and more than two entries where legal. Enum coverage uses only its single integral-type entry. Distinguish kind-only results with parent boundaries retained from composed class results.
- Leading, trailing, and inline colons; leading whitespace-only joins before classification, joins newly enabled by parent movement, protected joins, and trailing-colon separation with a fitting pair that must chop.
- Fitting one/two-entry leading continuations remain intact, including after multiline headers. Count-triggered short lists and multiline spans from entry syntax, comments, and partial separation chop the full sequence without propagating count triggers into child lists.
- Flat D + 1 starts after continued class names or primary-parameter closers; inline first-entry baselines; protected first entries, standalone commas, and comments guarding commas. Parent and child movements recalculate structural context without subtree shifts.
- Every owned boundary, removable inter-entry gaps, exact directives/disabled text, and exterior final-entry trivia. Preserve simple-type interiors and primary-base interiors in list-only results; composed descendants follow their own contracts.
- Earlier class width steps that suffice without internal chopping; whole-list separation before entry chopping, entry chopping before primary-base argument requests, and argument requests before later class fallbacks. Cover required normalization before width, stopping, full-line pressure, exhausted overlength, and one-fix stability.

## Examples

### Trailing-colon separation chops a fitting pair

Base-list-only result; the parent has already placed the trailing colon and body. The colon-through-last-entry span is multiline even though the pair fits.

Before:

```csharp
interface IFirst { }
interface ISecond { }
class C :
    IFirst, ISecond
{ }
```

After:

```csharp
interface IFirst { }
interface ISecond { }
class C :
    IFirst,
    ISecond
{ }
```

### More than two entries chop below an already placed colon

Base-list-only result; colon placement is parent-established.

Before:

```csharp
interface IFirst { }
interface ISecond { }
interface IThird { }
class C
    : IFirst, ISecond, IThird
{ }
```

After:

```csharp
interface IFirst { }
interface ISecond { }
interface IThird { }
class C
    : IFirst,
    ISecond,
    IThird
{ }
```

### A fitting two-entry leading continuation stays together

Already composed class/base-list layout; the multiline preceding header does not chop the base entries.

Before:

```csharp
interface IFirst { }
interface ISecond { }
public
    class C
    : IFirst, ISecond
{ }
```

After (unchanged):

```csharp
interface IFirst { }
interface ISecond { }
public
    class C
    : IFirst, ISecond
{ }
```

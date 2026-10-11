# TypeParameterConstraintClauseSyntax

## Syntax Kind And Owned Layout

`SyntaxKind.TypeParameterConstraintClause` (`TypeParameterConstraintClauseSyntax`): the same internal rules apply in every valid host, including body-bearing and semicolon-only methods, local functions, classes, structs, interfaces, record classes, record structs, delegates, and extension blocks. A parent's formatting support does not gate this contract.

| Component / boundary | Ownership |
| --- | --- |
| Clause start (`where`), sibling-clause order, and constraint-section placement | Parent-owned under [constraint sections](../constraint-sections.md) across all hosts |
| `where` / constrained name | Clause-owned boundary; name interior delegated |
| Constrained name / `:` | Clause-owned boundary and colon placement |
| `:` / first constraint | Clause-owned boundary, including eligible leading-colon joining |
| Each constraint | Clause-owned start; entire constraint interior delegated |
| Constraint / comma and comma / next constraint | Clause-owned boundaries, indentation, and trivia; authored comma separation preserved |
| After the last constraint token | Parent-owned, including the next clause, body, arrow, semicolon, and exterior trivia |

Individual constraint interiors remain opaque, including type syntax, `new()`, nullable constraints, and `allows ref struct`. Moving a constraint changes only its start boundary, not its descendant lines. This clause has no closing delimiter; closing-delimiter comment placement does not apply after its last constraint.

## Terms And Shared Rules

Use the [glossary](../../../../GLOSSARY.md). Binding shared rules: [foundation](../foundation.md), [attachment and delimiters](../attachment-and-delimiters.md), and [test contract](../test-contract.md).

The indentation baseline **B** is the parent-established expected structural level of `where`, expressed in whole indentation levels. Apply [constraint-section placement](../constraint-sections.md#placement) before resolving internal offsets. Expanded sibling clauses share the declaration-name continuation baseline; a fitting inline clause inherits its preceding direct header component's start baseline. Do not derive B from authored whitespace, the horizontal column of `where`, or a preceding clause's internal continuation.

Every line-leading direct part inside the clause uses **B + 1**: a separated constrained name, colon, constraint start, or standalone comma. Successive breaks do not accumulate indentation. Recalculate these offsets after parent placement changes; correction of the clause start itself remains parent-owned.

## Accepted Layouts And Triggers

- Before classification or width decisions, apply the eligible join below. A clause is then multiline exactly when its first token (`where`) and last constraint token occur on different physical source lines. Use this syntax span without inspecting descendant structure; breaks inside constraint interiors or boundary trivia count through the span.
- Every multiline clause takes the canonical shape, even with one constraint. Preserve authored multiline shape except at the selected joining boundary.
- A fitting single-line clause remains inline, including inside an expanded parent constraint section. Constraint count is not an expansion trigger, and multiline content outside the clause's syntax span does not make it multiline.
- A still-single-line clause expands for relevant width at its eligible step below. Correct owned indentation, comment placement, structural gaps, and configured EOLs independently of width. Inline space counts alone never trigger a diagnostic.

## Canonical Boundaries

When multiline shape is required:

- Keep `where` at its parent-owned start and B. Keep the constrained name beside `where` unless already separated or shared comment placement requires separation; a line-leading name uses B + 1. Never join an authored `where` / name break.
- Place `:` below the constrained name at B + 1. The first constraint follows the colon on that line when the joining rule permits; if protective trivia retains separation, its start still uses B + 1.
- Start each later constraint on a separate line at B + 1. Preserve whether a comma shares a line with its preceding constraint or starts on a later line. Standalone commas also use B + 1; the following constraint starts on a separate line. Do not join constraint / comma or comma / constraint boundaries.
- Remove structural blank and whitespace-only lines at every clause-owned boundary, including around comments and directives. Preserve the final code-line separation except at the eligible join. Blank lines inside delegated constraints, comment contents, or disabled text remain untouched.
- Preserve delegated constraint and name interiors exactly. Apply [inline-whitespace preservation](../foundation.md#indentation-and-whitespace) at boundaries remaining inline and shared EOL normalization only at owned boundaries.

### Leading colon / first constraint joining

The colon is eligible for joining to the first constraint only when it is on a different physical line from the constrained name's last token. At that eligible boundary, apply [whitespace-only joining](../foundation.md#whitespace-only-boundary-joining) with **one space**. Preserve already-inline whitespace. A colon sharing the constrained name's line does not join a separated first constraint.

Apply this join before classification and width decisions, and again after required movement. Canonical normalization can move a previously trailing colon below the name and thereby make the join eligible. Reconcile the resulting placement and B before another width decision. Joining owns only the colon / first-constraint boundary; it does not join `where` / name, name / colon, or entries / commas.

Apply [Guarded Boundaries](../attachment-and-delimiters.md#guarded-boundaries) whenever protective trivia prevents the join. Both guarded first and later constraints start at B + 1; the guard adds no level.

## Comments And Directives

Apply shared [comment ownership](../attachment-and-delimiters.md#comment-ownership) and [standalone comment indentation](../foundation.md#standalone-comment-indentation) at owned boundaries:

| Position | Placement |
| --- | --- |
| Same-line trailing comment after `where`, name, colon, constraint, or comma | Stays with its preceding token/child; spacing and comment interiors preserved |
| Standalone comment before a separated name, colon, or constraint | Precedes that following part at B + 1 |
| Standalone comment guarding a standalone comma | Own line before the comma at B + 1 |
| Trivia after the last constraint token | Parent-owned; no clause-owned closing-comment rule |

Preserve token/comment order and protected code-line separation. Apply shared [directive preservation](../foundation.md#comments-and-directives) and [configuration](../foundation.md#configuration): directives, their terminating EOLs, and disabled text remain exact; adjacent owned structural gaps remain removable. No rule here edits delegated or exterior contents.

## Parent Cooperation And Width Processing

1. Apply eligible joins, available required parent placement, and required multiline clause normalization before width-driven decisions.
2. Reconcile parent/child boundaries, joins, and baselines after required moves. A multiline clause requires the whole [constraint section](../constraint-sections.md) to expand in every host. Required method body/arrow placement belongs to the [method contract](method-declaration.md#constraint-section); other hosts do not acquire method body placement.
3. Apply earlier eligible parent width steps first. Whole-section placement precedes width-only clause expansion in every host. Methods first apply body movement under the [method width sequence](method-declaration.md#triggers-and-right-to-left-width-processing). Do not split a fitting clause merely because its earlier full line was overlong before those moves.
4. If relevant current lines still exceed the limit, expand the rightmost eligible single-line clause using its whole canonical shape. Reconcile resulting parent placement, joins, and baselines, then remeasure; proceed left only while needed. Clause-internal expansion precedes method parameter chopping and the later method fallbacks. It does not permit arbitrary splits inside constraints.
5. Stop width-driven breaks when the relevant lines fit. Preserve unavoidable overlength when no remaining permitted transformation can help, without an ineffective fix or repeated diagnostic. Independent and parent-requested clause formatting must agree and composed formatting must be stable in one fix.

Measure every **current full source line intersecting `where` through the last constraint token**, after required normalization, parent placement, and each permitted width step. Apply the [shared width convention](../foundation.md#trigger-model), including indentation, prefixes, suffixes, preserved inline spacing, comments, tabs, and UTF-16 measurement. Equality fits. Overlength confined to unrelated lines after a parent move does not expand the clause.

Contextual observation is limited to this current full-line measurement, structural baseline resolution, and the stated parent/clause cooperation. Hosts establish section placement and request clause formatting; independently analyzed clauses do not invoke parent operations. Host-owned violations must be discovered through host analysis. Other parent layout remains untouched unless its own contract requires a change. Do not preview or compensate for missing parent formatting; observe constraint multiline shape only through the clause's first/last-token physical span.

## Test Contract

Apply the [global test contract](../test-contract.md), including its boundary matrix. All conditional categories apply.

### Additional Required Cases

- Every valid host, including method block/expression bodies and semicolon-only abstract/interface/partial/extern forms, local functions, classes, structs, interfaces, record classes and structs, delegates, and extension blocks. Parent support must not gate identical internal behavior.
- One and multiple constraints; short inline, authored multiline, partially separated, and already canonical clauses. Cover span-based triggers inside opaque constraint syntax and boundary comments, plus multiline exterior trivia that does not trigger expansion. No constraint-count trigger.
- Parent-established line-leading and inline contexts, moved clauses, and method-name/header continuation contexts. Use expected structural B rather than authored indentation or token columns; every internal line-leading part stays at flat B + 1, including separated names and guarded first/later constraints.
- Every owned boundary and parent-owned exterior boundary; shared section placement, structural gaps, preserved `where` / name breaks, standalone commas and guarded punctuation, comment-table positions, and mixed comment/directive sequences. No closing-delimiter treatment after the final constraint.
- Leading-colon joins before classification and width, blank-line joins, already-inline spacing exercised incidentally, and absent eligibility when name and colon share a line. Cover classification and width after removed boundary breaks, colon movement newly enabling a join, all protective-trivia categories, guarded first constraints, and no joining of other boundaries.
- Exact delegated interiors for type, constructor, nullable, keyword, and anti-constraints, including `new()` and `allows ref struct`; irregular but compiling multiline type syntax, comments, and internal gaps remain untouched. No descendant reindentation or inspection-based special trigger.
- All-host section composition: any multiline clause expands the whole section; sibling clauses can remain internally single-line. Cover one/two clauses without count expansion, larger sections, authored and width-created multiline clauses, and changed section baselines. Method composition additionally requires the leading arrow below an expanded section and covers all method body/terminator forms.
- Width stopping after earlier body movement or whole-section placement, clause expansion before parameters/name/return type/type parameters, and rightmost-clause-first choices when several clauses are eligible. Cover full-line prefix/suffix pressure, at-limit acceptance, preserved spacing affecting width, and unrelated overlong body/comment lines after movement.
- Required multiline normalization and parent/child boundary/baseline reconciliation before width; independent and parent-requested results agree. Preserve prior permitted breaks and delegated/exterior contents; exhausted fallback yields no ineffective diagnostic and one-fix stability.
- Shared width/configuration permutations, exact directives and disabled text under relevant symbol configurations, other parent layout preserved, and clause-kind-only versus composed results with section placement established where required.

## Examples

### Multiline normal shape (clause-kind-only; parent-established B = 1)

Before:

```csharp
class C<T>
    where T : class,
System.IDisposable, new()
{ }
```

After:

```csharp
class C<T>
    where T
        : class,
        System.IDisposable,
        new()
{ }
```

### Guarded first constraint (composed method result)

Before:

```csharp
interface I
{
    void M<T>()
        where T
            : // category
class, new();
}
```

After:

```csharp
interface I
{
    void M<T>()
        where T
            : // category
            class,
            new();
}
```

### Delegated constraint interior (clause-kind-only; parent-established B = 1)

Only the type constraint's start moves; its interior lines remain exact.

Before:

```csharp
struct S<T>
    where T : System.Collections.Generic.IEnumerable<
  int
  >
{ }
```

After:

```csharp
struct S<T>
    where T
        : System.Collections.Generic.IEnumerable<
  int
  >
{ }
```

### All-host internal contract (clause-kind-only; parent-established placement)

The parent-established section starts already satisfy the shared contract. B is 1 for the delegate clause and 2 for the extension clause; final exterior boundaries remain unchanged.

Before:

```csharp
delegate void D<T>()
    where T : class,
new();

static class Extensions
{
    extension<T>(T value)
        where T : class,
System.IDisposable
    {
        public void DisposeNow() => value.Dispose();
    }
}
```

After:

```csharp
delegate void D<T>()
    where T
        : class,
        new();

static class Extensions
{
    extension<T>(T value)
        where T
            : class,
            System.IDisposable
    {
        public void DisposeNow() => value.Dispose();
    }
}
```

### Multiline clause expands the method section (composed result)

Before:

```csharp
class C
{
    T M<T, U>() where T : class,
        new() where U : class => new T();
}
```

After:

```csharp
class C
{
    T M<T, U>()
        where T
            : class,
            new()
        where U : class
        => new T();
}
```

### Section placement satisfies width (composed method result)

At `max_line_length = 50`, move the body, then the section. The constraint line is exactly 50 characters including its eight leading spaces; stop without clause-internal expansion or earlier header fallbacks.

Before:

```csharp
class C
{
    void M<T>() where T : class, System.IDisposable, new() { }
}
```

After:

```csharp
class C
{
    void M<T>()
        where T : class, System.IDisposable, new()
    { }
}
```

# Constraint Sections Across All Hosts

## Scope And Ownership

Apply this parent-owned contract to methods, local functions, classes, structs, interfaces, record classes, record structs, delegates, and extension blocks. Section placement does not depend on support for the host's other formatting.

| Boundary | Owner |
| --- | --- |
| Last preceding header component / first `where` | Host's constraint-section operation |
| Last constraint token / next `where` | Host's constraint-section operation |
| Each clause's internal boundaries | [Reviewed constraint-clause tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterConstraintClause/) |
| After the final clause, other header boundaries, and child interiors | Their respective host or child contracts |

The section operation changes only clause-start boundaries. It preserves clause order, individual constraint interiors, and all other host boundaries. Method body/arrow reconciliation follows the [reviewed method tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/MethodDeclaration/); other hosts acquire section placement, not method body placement.

## Placement

Apply eligible clause-owned joins before classifying the section. Chop the whole section and place it below the preceding header, one clause per line, when any condition holds:

- The preceding header spans multiple physical lines from its first non-attribute token through its last token before the section.
- The section contains more than two clauses.
- Any `where` starts on a different line from its preceding code token.
- Any clause is multiline under its [reviewed contract](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterConstraintClause/LayoutTests.cs).
- The eligible section-width step requires chopping and placement.

Otherwise, one or two fitting clauses may remain inline. Count clauses, not individual constraints. Chopping and placing the section does not require expanding fitting single-line clause interiors.

Every clause in the chopped section starts one indentation level beyond the declaration-name component's current structural baseline. A method's explicit-interface specifier and identifier form that component; an extension block uses its declaration start. Sibling starts align and never inherit indentation from a preceding constraint continuation or closing delimiter. Normalize clause-start indentation, structural gaps, configured EOLs, and boundary comments through the shared [trivia rules](foundation.md#indentation-and-whitespace). Preserve directives, disabled text, and comment ownership; inline gaps follow [inline spacing](../../../.agents/skills/formatter-workflow/references/common-rules.md#inline-spacing). The final clause's exterior boundary remains outside this operation.

## Processing And Width

1. Apply eligible clause-owned joining and required section placement before formatting clause interiors. Use the resulting clause baseline, not a temporarily inline sibling's position on a preceding continuation.
2. Normalize required child layout and clause interiors. Reconcile section placement and clause baselines after actual child changes before width decisions.
3. Apply earlier eligible host width steps. Methods move their body before the section under their [reviewed width sequence](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/MethodDeclaration/WidthTests.Constraints.cs).
4. If an eligible single-line clause's current full line remains overlong, chop and place the whole section before expanding clause interiors. Recheck the resulting lines; stop width-driven changes when they fit.
5. Expand still-overlong eligible clauses right to left through their owning contract. Reconcile any resulting section placement before formatting sibling interiors or applying a further width fallback.
6. Apply remaining declaration-list width fallbacks only after section and clause placement has settled: chop a nonempty parameter list before splitting the type-parameter list, remeasuring after each step and stopping when the lines fit. Host-specific steps between those list fallbacks follow their owning contracts. Reconcile resulting multiline headers and child baselines without undoing previous breaks. Other header/body transformations require their own host contracts.

Use the [shared full-line width convention and declaration measurement bounds](foundation.md#trigger-model), including current prefixes, suffixes, comments, indentation, and preserved whitespace within that context. Keep unavoidable overlength when no remaining permitted transformation can help. Hosts must discover section corrections and establish placement before requesting clause interiors; independently analyzed clauses must not invoke host formatting. Composed formatting must be stable in one fix.

## Test Contract

Apply the [global test contract](test-contract.md), including its boundary matrix, to the two owned boundary categories. All conditional categories apply.

- Every host; fitting inline and aligned multiline sections; one, two, and more than two clauses, including count-triggered expansion within the width limit.
- A sibling sharing the last constraint's continuation line, including an already canonical preceding clause. Place the sibling before resolving its interior indentation.
- Required section chopping and placement after authored clause/header breaks, delegated multiline constraints, child-list normalization, and width-driven clause expansion; mixed inline/newlined clauses settle as one section.
- Structural name baselines in nested and continued declarations, tabs/custom indentation, and configured/inferred EOLs.
- Comments and directives at the header/section and sibling boundaries; exact disabled text under active-symbol variants. Preserve final-clause exterior trivia and other host layout.
- Whole-section width chopping and placement even when moving only the last clause would suffice; width stopping after section placement, subsequent rightmost-clause expansion, and declaration-list fallback only when still needed. Verify one-fix stability and compilation.
- Parent-only placement violations, including a single clause, must be discoverable through the host. Analysis and fixing must agree when completed member formatting removes constraint-section width pressure.

## Example

Before:

```csharp
class C<T, U>
    where T
        : class,
        new() where U : class,
new()
{ }
```

After (section placement and clause formatting):

```csharp
class C<T, U>
    where T
        : class,
        new()
    where U
        : class,
        new()
{ }
```

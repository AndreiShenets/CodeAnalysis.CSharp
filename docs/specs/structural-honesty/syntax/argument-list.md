# ArgumentListSyntax

## Syntax Kind And Owned Layout

`SyntaxKind.ArgumentList` (`ArgumentListSyntax`): the same internal rules apply in every valid host under the [all-host default](../foundation.md#all-host-default).

Hosts include invocation expressions (ordinary, member/conditional-access, delegate, function-pointer, and other invoked-expression forms), explicit and implicit object creation, `base`/`this` constructor initializers, and primary-constructor base types. Attribute argument lists and bracketed argument lists are different syntax kinds. An omitted object-creation argument list must not acquire one.

| Boundary | Ownership |
| --- | --- |
| Preceding component / `(` | Parent-owned placement and any explicitly required joining |
| After `(` / first argument | List-owned start placement, breaks, and trivia |
| Each argument | List-owned start; complete argument interior delegated |
| Argument / comma / following argument | List-owned separator placement and boundary trivia |
| Last entry / `)` | List-owned closing placement and boundary trivia |
| Following code and exterior trivia after `)` | Parent-owned |

Shared rules: [foundation](../foundation.md), [attachment and delimiters](../attachment-and-delimiters.md), and [test contract](../test-contract.md). Apply the [common comma-separated-list rules](../../../../.agents/skills/formatter-workflow/references/common-rules.md#structural-layout) at the opener baseline below. Empty argument lists select the [shared empty-list joining pattern](../../../../.agents/skills/formatter-workflow/references/common-rules.md#joining) under the [local profile](#empty-lists), matching the [ParameterList executable contract's](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ParameterList/LayoutTests.cs) selection.

Named-argument prefixes, `ref`/`in`/`out` syntax, declarations inside arguments, expression syntax, and descendant literal/comment contents are argument interiors. Moving an argument changes its start boundary, not its descendant indentation. Independently supported descendants retain their own formatting contracts.

## Accepted Layouts And Triggers

A nonempty list requires chopping when the applicable maximum line length is exceeded or its opening and closing parentheses occupy different physical lines. Argument count alone does not expand a list. Physical breaks inside arguments, comments, and literals count. Preserve short single-line lists and authored multiline nonempty shape. Multiline content outside the opening-through-closing-parenthesis span alone does not expand a short list.

Measure complete current source lines intersecting that span, including prefixes, suffixes, and comments after available parent placement, required joining, and indentation normalization. Equality fits; tabs and UTF-16 width follow the foundation. Incorrect owned indentation, EOLs, structural gaps, and comment placement independently require correction.

### Empty lists

For an empty `ArgumentListSyntax` in every host, join multiline `(` / `)` with no separator only when the complete interior consists of whitespace and EOL trivia, removing intervening structural gaps. Preserve already-inline spacing. Any comment, directive, disabled text, or other non-whitespace trivia protects the interior from joining. In protected multiline lists, place `)` at the opener's expected structural baseline and remove permitted structural blank lines while preserving protected content. Width alone does not expand an empty list. Placement of `(` relative to the preceding component remains parent-owned.

The human [selected this rule during migration #259](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/259#issuecomment-6612263607), superseding the earlier unconditional preservation of authored multiline empty lists. The [prepared ArgumentList tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ArgumentList/LayoutTests.cs) capture joining, protected multiline shape, and inline-spacing preservation; actual test-diff review and dependent implementation remain separate checkpoints.

## Canonical Boundaries

The baseline **B** is the opener's expected structural indentation level. An attached opener inherits the start level of the preceding direct component: the invoked expression, object-creation type or `new` keyword, initializer keyword, or primary-base type. Use that component's start, not a closing-token line inside its delegated interior, the opener's horizontal column, or authored whitespace.

A preserved detached opener uses its host's ordinary structural continuation level, one level beyond the host's start unless the owning contract specifies a shared section baseline. Apply the [shared continuation rules](../foundation.md#indentation-and-whitespace): successive breaks at the same structural level do not accumulate indentation. Constructor-initializer context follows the specific clause below.

Apply the shared comma-separated-list boundaries at **B**: expanded argument starts and guarded standalone commas use **B + 1**; the closer uses **B**. Remove owned structural gaps, preserve inline spacing, and retain delegated argument interiors. Opener start corrections, attachment, and suffix placement remain parent-owned. The list introduces no opener joining or detachment. Recalculate list-relative offsets after parent movement or joining; independently initiated and parent-requested formatting resolve the same structural context. Argument interiors remain delegated to independently supported descendants.

## Comments And Directives

Apply the shared [comment ownership](../attachment-and-delimiters.md#comment-ownership) and [directive rules](../foundation.md#comments-and-directives). Same-line opener comments stay with `(`; entry/comma trailing comments stay with their token. Standalone comments before or between arguments accompany the following argument at **B + 1**, as do guards before standalone commas. Standalone comments after the last argument, or in a protected empty multiline list, remain attached to `)` but use **B + 1** under the common list-closer rule; `)` itself stays at **B**. Preserve comment order and code-attached interiors.

## Parent Cooperation And Width

Parent-requested and independent formatting use the same internal rules and resolved baseline. Apply available parent-owned placement before list width checks. An unspecified or unimplemented parent does not disable list normalization or authorize new parent joins, movement, or width sequences.

Independent list width includes shared prefixes and suffixes even if their text remains overlong after nonempty-list expansion. Once owned normalization is exhausted, remaining overlength must not produce repeated diagnostics. Preserve unavoidable argument-interior overlength without inventing additional descendant splits or shifting whole expressions.

For [generic invocations](invocation-expression.md) and [explicit generic creation](object-creation-expression.md), the enclosing owner requests eligible value-argument chopping before width-only supplied-type-argument chopping in its expression/type child, under [type-argument cooperation](type-argument-list.md#parent-cooperation-and-width-processing). Primary-base calls follow the same relative order through their entry owner. Normalize required child shapes first; remeasure after each actual change. The argument list does not inspect or rewrite sibling type arguments.

### Constructor-initializer context

Follow the [initializer's flat component baselines](constructor-initializer.md#canonical-shape-and-context), including attached keyword and protected detached-opener placement, and the [constructor-owned width stopping points](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ConstructorDeclaration/WidthTests.cs). The constructor migration does not implement child-interior/width composition; its [deferred requirement accounting](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/272#issuecomment-6609043474) and historical fixtures retain that scope. Recalculate the argument baseline after initializer movement or opener joining; settle resulting header/body requirements before earlier width steps. A multiline preceding signature alone does not expand a short initializer argument list.

### Primary-base context

Follow [primary-constructor base-type placement and joining](primary-constructor-base-type.md#joining-baselines-and-triggers). The entry owner supplies attached or protected-detached opener context; the argument list retains its own interior rules. In classes, respect the approved [class width stopping points](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ClassDeclaration/WidthTests.cs); remaining class width cooperation is tracked in [#230](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/230) through base-list and primary-base owners. Other declaration hosts retain their own outer-boundary contracts. Recalculate list-relative offsets after actual entry movement or joining; base-list count and multiline-header triggers do not become argument-list triggers.

## Test Contract

Apply the [global test contract](../test-contract.md), including its boundary matrix. All conditional categories apply; additionally require one-application composition.

- Representative compiling cases for every host above, including conditional invocation, delegate and function-pointer calls, explicit/implicit creation, both initializer keywords, and primary-base calls. Parents without their own formatter retain their boundaries while their lists normalize.
- Empty/nonempty and single/multiple arguments; authored/width-required multiline shape; no count-only or outside-multiline trigger; omitted creation lists stay absent.
- Attached and preserved detached openers; attached baselines follow the preceding component's start even when its closing token is on another line. Cover flat continuations, nested structural levels, and parent/list baseline changes without list-owned opener movement.
- Every owned internal boundary and comment position above, including standalone commas and guarding comments, opener-attached comments, and directive partitions under relevant symbols. Apply shared trivia/configuration permutations at owned boundaries.
- Ordinary/named/ref/in/out arguments, declarations, nested expressions, and literals. List-only cases preserve delegated interiors; composed cases include nested lists, blocks, and other independently supported descendants, without a subtree indentation shift.
- Constructor/initializer/list baseline changes after joining and width steps, continued names, both colon placements, leading-arrow/body consequences, and independent-versus-parent consistency.
- Full-line prefix/suffix and comment pressure under every host category, empty-list non-expansion, unavoidable overlength, and stable exhausted fixes; earlier contracted parent width steps can satisfy width before list expansion.
- Exterior parent boundaries and distinct attribute/bracketed argument-list boundaries remain delegated; independently supported descendants still format through traversal.
- Value-argument width steps before supplied-type-argument width steps in generic invocation, explicit creation, and primary-base contexts; sufficient argument chopping leaves type arguments compact, with independent discovery and composed results agreeing.

## Examples

### Nested invocation lists without parent-expression movement

Composed argument-list result: the invocation and statement starts are already placed; each list owns only its internal boundaries.

Before:

```csharp
class C
{
    void M()
    {
        System.Console.WriteLine(System.Math.Max(1,
2));
    }
}
```

After:

```csharp
class C
{
    void M()
    {
        System.Console.WriteLine(
            System.Math.Max(
                1,
                2
            )
        );
    }
}
```

### Preserved detached opener

List-only result: the opener already occupies the invocation's continuation level. The list does not join it to the invoked expression.

Before:

```csharp
class C
{
    void M()
    {
        System.Console.WriteLine
            (
1);
    }
}
```

After:

```csharp
class C
{
    void M()
    {
        System.Console.WriteLine
            (
                1
            );
    }
}
```

### Primary-base arguments with parent placement retained

List-only result: type-header and body placement remain as authored.

Before:

```csharp
class B(int first, int second) { }
class C(int value) : B(
value, value) { }
```

After:

```csharp
class B(int first, int second) { }
class C(int value) : B(
    value,
    value
) { }
```

### Initializer-owned placement and list-owned expansion

Composed constructor, initializer, and argument-list result.

Before:

```csharp
class C : System.Exception
{
    public C(string message, System.Exception inner) : base(
message, inner) { }
}
```

After:

```csharp
class C : System.Exception
{
    public C(string message, System.Exception inner)
        : base(
            message,
            inner
        )
    { }
}
```

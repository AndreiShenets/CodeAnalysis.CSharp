# RefTypeSyntax

## Syntax Kind And Owned Layout

`SyntaxKind.RefType` (`RefTypeSyntax`), in every valid host. The node contains `ref`, optional `readonly`, and one direct underlying type child.

Hosts include method and local-function returns, delegate returns, property and indexer types, explicit lambda return types, ref fields, ref locals (including `for` initializers), and `foreach` types. A ref type inside a `scoped` type wrapper follows the same rules. Parent formatting need not be supported for these internal rules to apply.

| Component / boundary | Ownership |
| --- | --- |
| Before `ref`, including placement of the whole ref type | Parent-owned |
| `ref` / optional `readonly` | Ref-type-owned indentation, code-line separation, gaps, EOLs, and boundary comments |
| Last keyword / underlying type | Ref-type-owned start placement and boundary trivia |
| Underlying type interior | Delegated to its own syntax kind; never shifted as a unit |
| After the underlying type and following code | Parent-owned; ref-type formatting does not move a declaration name, terminator, or other exterior component |

Ref parameter modifiers, function-pointer parameter/return modifiers, ref expressions, and the modifier of a `ref struct` are different syntax and do not acquire formatting rules from this contract.

## Terms And Shared Rules

Use [host, indentation baseline, continuation line, accepted layout, and comment ownership](../../../../GLOSSARY.md). Binding shared rules: [foundation](../foundation.md), [attachment and delimiters](../attachment-and-delimiters.md), and [test contract](../test-contract.md).

### Internal continuation indentation

Line-leading `readonly` and the underlying type start use the enclosing construct's ordinary continuation level: one indentation level beyond the structural baseline of the declaration, statement header, or other host establishing the ref type's placement. Resolve that level from structural context, not authored whitespace or the horizontal column of an inline `ref`.

- When `ref` begins a declaration at its baseline, separated internal parts use one additional level.
- When `ref` follows inline modifiers or other host text, separated internal parts use that same ordinary continuation level.
- When `ref` already occupies the host's continuation level, separated internal parts align with it; do not add another level.
- Successive internal breaks do not accumulate indentation. An intervening `scoped` wrapper does not itself add a level. Nested hosts establish their own structural baselines.

For a method declared at level 1, internal parts use level 2 whether `ref` starts the header, follows `public` inline, or has already moved to level 2 below `public`. For a ref local declared at level 2, internal parts use level 3. In a `foreach` at level 2, internal parts use level 3 whether the ref type starts after `foreach (` or already occupies that continuation level.

The ref-type formatter uses the resolved placement context only for these internal offsets. It does not correct parent-owned placement or simulate missing parent formatting. After parent movement, recalculate this continuation level before internal normalization.

## Accepted Layouts And Triggers

Both `ref T` and `ref readonly T` may remain on one line. Preserve horizontal whitespace at boundaries remaining inline; inline space counts are not violations.

Preserve every authored combination of internal code-line breaks: after `ref`, before the underlying type, or both. Partial separation does not require full separation. No ref-type boundary opts into code-line joining.

Triggers are incorrect owned indentation, structural gaps, configured EOLs, or comment placement. Correct these boundaries while retaining authored code-line separation. Remove blank and whitespace-only lines at internal boundaries, including permitted gaps around comments and directives; retain the final break between previously separated code parts.

Neither width nor multiline underlying-type content introduces an internal break. The underlying type's formatter may change its own interior; that does not require separating the type from the preceding ref-type keyword. Preserve delegated interiors even when their formatting is irregular.

## Comments And Directives

Apply the shared comment-ownership and standalone-comment indentation rules at the two internal boundaries.

| Comment position | Required treatment |
| --- | --- |
| Same-line trailing comment after `ref` or `readonly` | Retain attachment, inline spacing, order, and exact comment interiors |
| Multiline comment trailing either keyword | Place the following part below the comment's final line at internal continuation indentation |
| Single-line block comment between parts | Does not by itself introduce a code-line break |
| Trailing line comment | Following code remains on a later line |
| Standalone comment before an internal part | Attach to that part at its continuation indentation; put the part below the comment if it shares the comment's final line |

Comments add no indentation level. A comment-required break does not force other internal boundaries to break. Preserve same-line comment sequences and their ownership under the shared rules.

Preserve directive text, whitespace, order, and terminating EOL exactly, even when configured EOLs differ. Remove only permitted surrounding structural gaps; preserve disabled text and active-code separation. Comments before `ref`, trivia after the type, and comments inside the underlying type remain with their respective owners.

## Width, Configuration, And Parent Cooperation

Ref-type formatting has no width-reduction step. An otherwise accepted ref type produces no diagnostic solely because a relevant line exceeds `max_line_length`; no internal split is requested by a parent's width processing.

Parent operations may place the whole ref type under their own contracts. In particular, the [reviewed method return-type fallback](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/MethodDeclaration/WidthTests.cs) continues to move the whole child without rewriting its interior. Ref-type normalization then uses the resulting continuation context; its interior behavior remains with [#263](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/263).

When internal formatting changes physical multiline shape, parents whose contracts depend on that shape must reconcile their owned placement in the same fix. Method attribute separation, constraint placement, and body placement follow the method contract. This grants no ref-type-owned edits to those boundaries and enables no additional parent formatting.

Inherit shared `indent_style`, `indent_size`, and configured/inferred `end_of_line` behavior, including invalid-setting fallbacks and protected trivia. Normalize existing as well as introduced owned EOLs. No ref-type-specific configuration is introduced.

## Test Contract

Apply the [global test contract](../test-contract.md), including its boundary matrix. All conditional categories apply.

### Additional Required Cases

- Both ref and ref-readonly forms across every listed host, including body-bearing and semicolon-only methods, nested hosts, and `scoped` wrappers. Distinguish other ref-bearing syntax from actual ref-type nodes.
- Every authored internal break combination, including partial separation, with no joining or mandatory full expansion. Cover structural gaps and shared comment/directive permutations at both owned boundaries.
- Declaration-leading `ref`, inline prefixes before `ref`, and an already-continued whole ref type. Cover the method, local, and `foreach` baselines above, multiple preceding host continuations without accumulated indentation, and representative nested, tab, and custom-size contexts.
- Same-line trailing multiline comments after each keyword, required following-part placement, fitting single-line block comments, leading comments sharing their final line with an internal part, and mixed comment sequences.
- Delegated generic, tuple, qualified, array, and nullable type interiors, including multiline children that do not introduce a break before the type. Normalizing the ref-type boundaries preserves the exact delegated interior bytes.
- Line length alone never introduces an internal break, including after indentation normalization. Parent whole-child width movement follows its own contract; unavoidable overlength creates no ineffective ref-type diagnostic.
- Ref-type normalization preserves parent-owned exterior boundaries, including unsupported parent layouts.
- Composed parent/child normalization after authored or comment-required internal breaks, including method attributes, constraints, block/expression bodies, and parent width movement. Verify a stable result in one fix and on the second pass.

## Examples

### Internal continuation levels

Before:

```csharp
class C
{
    ref
readonly
int M()
    {
        throw new System.Exception();
    }

    public ref
readonly
int M2()
    {
        throw new System.Exception();
    }

    public
        ref
readonly
int
        M3()
    {
        throw new System.Exception();
    }

    void N()
    {
        int value = 0;
        ref
readonly
int alias = ref value;
    }
}
```

After (ref-type-owned boundaries only):

```csharp
class C
{
    ref
        readonly
        int M()
    {
        throw new System.Exception();
    }

    public ref
        readonly
        int M2()
    {
        throw new System.Exception();
    }

    public
        ref
        readonly
        int
        M3()
    {
        throw new System.Exception();
    }

    void N()
    {
        int value = 0;
        ref
            readonly
            int alias = ref value;
    }
}
```

### Foreach continuation

Before:

```csharp
class C
{
    void M(System.Span<int> values)
    {
        foreach (ref
readonly
int item in values)
        { }
    }
}
```

After (ref-type-owned boundaries only):

```csharp
class C
{
    void M(System.Span<int> values)
    {
        foreach (ref
            readonly
            int item in values)
        { }
    }
}
```

### Trailing multiline comment

Before:

```csharp
class C
{
    public
        ref /* explanation
               continued */ readonly int M()
    {
        throw new System.Exception();
    }
}
```

After (ref-type-owned boundaries only):

```csharp
class C
{
    public
        ref /* explanation
               continued */
        readonly int M()
    {
        throw new System.Exception();
    }
}
```

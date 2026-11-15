# Attachment And Delimiters

## Role Model

Use the [glossary's host, attached block, and leading part](../../../GLOSSARY.md#blocks-and-their-parts) roles.

### Hosts

Hosts own outer placement. Examples include assignments, member headers, lambdas, anonymous methods, and statement headers (`if`, `for`, `catch`, `switch`). The owning syntax contract defines the placed construct's indentation.

Declaration hosts place constraint-clause starts under [constraint sections](constraint-sections.md), independently of their other header/body formatting. Internal boundaries belong to the [reviewed constraint-clause contract](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterConstraintClause/).

Every valid attribute host applies [host-owned exterior attribute placement](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/360#issuecomment-6636919265), even without broader host formatting. The containing parent places the first `[`, while the attribute host owns inter-list and final-list / following-code boundaries. Attribute-list interiors follow their [approved executable contract](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AttributeList/), with [retained host cooperation](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/360#issuecomment-6636919265) governing shape, baselines, and width order.

### Attached blocks

Delimited regions `(...)`, `[...]`, `{...}`, and `<...>` remain attached to their identifier or expression even across lines. Apply the [attached-block rules](#attached-block-rules).

### Leading parts

Leading parts stay attached to the construct they introduce and do not become independent bodies.

Preserve authored operand separation except at explicitly selected [whitespace-only joining boundaries](foundation.md#whitespace-only-boundary-joining). Apply the shared [guarded-boundary rules](#guarded-boundaries) when protective trivia prevents joining.

Examples:

- `=` when it leads a declaration or assignment value on the next line
- `=>` when it leads an expression body on the next line
- `:` when it leads a constructor initializer on the next line
- `:` when it leads a [base list](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/BaseList/)
- `:` when it leads the constraints of a multiline [type-parameter constraint clause](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterConstraintClause/LayoutTests.cs)
- `await`
- `return`
- `yield return`
- `throw`
- `new`
- spread `..`
- `ref`, `in`, `out`, `ref readonly`
- prefix unary operators

`await`, `return`, and `yield return` participate in the beginning of the following layout block. Multiline formatting does not introduce a line break after them or a separate indentation level for the expression they precede. This also applies when combined as `return await`.

`=`, `=>`, constructor-initializer `:`, and base-list `:` may either end the host line or begin the continuation line where the owning syntax spec accepts both [leading-part placements](../../../GLOSSARY.md). Preserve the authored placement unless the owning syntax spec requires a different one. Syntax specs state required placements and which placement the formatter uses when it introduces the break itself. After an expanded method constraint section or a separated constructor initializer, `=>` must begin the body continuation line. A trailing arrow, initializer colon, or base-list colon does not join a separated operand.

## Attached-Block Rules

- Every separate `(...)`, `[...]`, `{...}`, or `<...>` is treated as a block.
- If a block is attached to an identifier or access expression, it remains part of that identifier or access expression.
- Split identifier-plus-block forms still count as one attached construct.
- Within their declaration contracts' scope, methods and constructors (joining deferred under [#45](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/45)), and [classes](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ClassDeclaration/LayoutTests.cs) join a separated parameter opener to the preceding name or type-parameter child with no space at a whitespace-only boundary. Constructor initializers and [primary-base types](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/PrimaryConstructorBaseType/) likewise join their keyword or type to an argument opener with no space. Apply the shared joining rule before classification and width decisions, and again after required child moves; already-inline spacing remains unchanged.
- In a method, constructor, or class header, a parameter list detached by protective trivia uses the same header-continuation level as other direct components; it does not add another header level. A detached method or class type-parameter list also uses that level, and its name / `<` boundary remains unchanged. List interiors belong to their own kinds. In a [parameter list](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ParameterList/HostTests.cs), parameters indent one level beyond the expected structural level of `(`, and `)` returns to that baseline. Recalculate the baseline when joining attaches an opener. Authored whitespace does not determine that level. A closing delimiter does not create a new body baseline.
- [Type-parameter-list tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterList/) define the reviewed internal contract across all hosts, including attached/detached opener baselines, entry/closing-delimiter indentation, and final width-fallback cooperation. Whole-list start placement remains parent-owned.
- [Type-argument-list tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeArgumentList/) define the ordinary and omitted-only profiles. [Generic-name tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/GenericName/) define identifier/`<` joining and attached or protected-detached opener baselines; declaration type-parameter detachment rules do not transfer to that boundary.
- [Attribute lists](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AttributeList/) use their own all-host delimiter, target, entry, comma, and grouping rules. Placing an attributed parameter or type-parameter entry does not transfer its internal attribute boundaries to the containing list.
- Already-compact empty blocks stay compact unless internal comments trigger expansion under the owning contract. Authored multiline empty layouts retain their shape except at explicitly selected [empty-list joining boundaries](../../../.agents/skills/formatter-workflow/references/common-rules.md#joining).
- Empty [parameter lists](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ParameterList/LayoutTests.cs) and [argument lists](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ArgumentList/LayoutTests.cs) select shared whitespace-only empty-interior joining through their reviewed owning contracts. Other syntax classes retain their own selections.
- Single-entry blocks expand when the single entry becomes multiline.

## Split Forms

The following remain attached forms rather than detached bodies:

- declaration or assignment host on one line and leading `=` on the next line
- identifier on one line and `(` on the next line where the owning contract preserves that separation, including protective trivia in method and constructor headers
- identifier plus `<...>` fallback plus `(...)`
- chained attached sequences such as `GetClients(...)[...]`

## Guarded Boundaries

At every owned boundary eligible for [whitespace-only joining](foundation.md#whitespace-only-boundary-joining), protective trivia prevents joining and preserves code-line separation. Preserve code/comment order and attachment; apply the [comment-ownership rules](#comment-ownership) and shared [directive preservation](foundation.md#comments-and-directives).

Apply the shared [comment-placement rules](#comment-ownership) even when following code currently shares a multiline guard's final line.

Guarding trivia introduces no indentation level. Separated following code uses the structural indentation required by its owning syntax contract: [leading-arrow expressions](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ArrowExpressionClause/LayoutTests.cs) add a level below the arrow; [initializer keywords](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ConstructorInitializer/LayoutTests.cs) retain the initializer continuation level. A joining barrier does not change those syntax-specific baselines.

## Comment Ownership

- A comment before the first block entry attaches to the first entry, except opening-delimiter trailing comments retained by the owning syntax contract. In a parameter list, a same-line comment after `(` stays with `(` when the list expands; the same rule applies to `<` in a [type-parameter list](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterList/LayoutTests.cs) and `[` in an [attribute list](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AttributeList/TriviaTests.cs).
- A standalone comment between entries attaches to the following entry.
- A standalone comment guarding standalone punctuation aligns with that punctuation and precedes it on a separate line. Use the punctuation baseline required by its owning syntax contract, not an arbitrary syntax parent's indentation: [parameter-list commas](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ParameterList/LayoutTests.cs) use parameter indentation; [type-parameter-list commas](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterList/LayoutTests.cs) and [attribute-list commas](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AttributeList/TriviaTests.cs) use their respective entry indentation; [explicit-interface terminal dots](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ExplicitInterfaceSpecifier/TriviaTests.cs) use the specifier's continuation level; [method semicolons](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/MethodDeclaration/LayoutTests.cs) and [constructor semicolons](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ConstructorDeclaration/LayoutTests.cs) use the first header token's baseline. Preserve comment/token order and code-line separation; a following entry starts on the next line where the owning expanded-list shape requires it. This rule does not enable formatting of other punctuation or establish new baselines.
- A leading comment precedes its following construct: when the comment's final line also contains that construct's first token, place the construct below the comment at its indentation baseline. This is a common comment-placement rule, independent of the construct's multiline classification. Preserve comment text and existing exterior gaps.
- A same-line trailing comment remains attached to its owning token or preceding entry, including the last entry, and stays beside it during formatting.
- At an owned boundary, a multiline ordinary comment trailing preceding code requires following code below the intervening comment sequence's final line, at the following part's required structural indentation. Preserve attachment, order, and same-line comment grouping. A single-line block comment does not itself require separating inline code; comments add no indentation level.
- At owned boundaries, preserve the horizontal whitespace before a same-line trailing comment, including after an opening delimiter. Spacing alone does not trigger a fix.
- A standalone comment after the last entry attaches to the closing token, but uses one indentation level beyond that token's structural baseline under the [common list-closer rule](../../../.agents/skills/formatter-workflow/references/common-rules.md#structural-layout). This also applies to standalone comments inside protected empty lists; the closer itself keeps its normal baseline.
- A comment reattached to the closing token is placed on its own line immediately before the closing delimiter.
- At other owned boundaries, comments use the indentation associated with their attached component. Attachment to a list's closing token does not override the interior-comment indentation above.

Comments and blank lines do not themselves introduce indentation levels. Apply [standalone comment indentation](foundation.md#standalone-comment-indentation) at owned boundaries; same-line trailing comments attached to code retain exact interior bytes. Apply the shared structural-gap rules around comments. Standalone comments inside a `BlockSyntax` remain at statement indentation in every context, including before its closing brace.

## Examples

### Standalone comment guarding a method semicolon

Before:

```csharp
class C
{
    string M()
        => // expression
            string.Empty
            /* terminator */ ;
}
```

After:

```csharp
class C
{
    string M()
        => // expression
            string.Empty
    /* terminator */
    ;
}
```

### Leading comment before a construct

Before:

```csharp
class C
{
    /* exterior
       comment */ public void M() { }
}
```

After:

```csharp
class C
{
    /* exterior
       comment */
    public void M() { }
}
```

### Attached leading part

The three-hop chain below exceeds the confirmed 80-character threshold under default configuration.

Before:

```csharp
class C
{
    string M()
    {
        var value
            = service.GetClientConfiguration().GetRepositoryConfiguration().GetCurrentValue();
    }
}
```

After:

```csharp
class C
{
    string M()
    {
        var value
            = service
                .GetClientConfiguration()
                .GetRepositoryConfiguration()
                .GetCurrentValue();
    }
}
```

Before:

```csharp
class C
{
    async Task M()
    {
        int result =
            await MyMethodAsync
                (
                    1
                );
    }
}
```

After:

```csharp
class C
{
    async Task M()
    {
        int result =
            await MyMethodAsync
                (
                    1
                );
    }
}
```

Before:

```csharp
class C
{
    void M()
    {
        var value = service.GetClients(firstArgument, secondArgument, thirdArgument)[firstArgument, secondArgument, thirdArgument].GetValue();
    }
}
```

After:

```csharp
class C
{
    void M()
    {
        var value =
            service
                .GetClients(
                    firstArgument,
                    secondArgument,
                    thirdArgument
                )[
                    firstArgument,
                    secondArgument,
                    thirdArgument
                ]
                .GetValue();
    }
}
```

Before:

```csharp
class C
{
    void M()
    {
        GetValue(
            firstArgument, secondArgument /* keep */);
    }
}
```

After:

```csharp
class C
{
    void M()
    {
        GetValue(
            firstArgument,
            secondArgument /* keep */
        );
    }
}
```

# GlobalStatementSyntax

Agreed in [#305](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/305); subject to [source authority](../index.md#sources-and-status) and the [formatter workflow](../../../../.agents/skills/formatter-workflow/SKILL.md).

## Invisible Wrapper

`SyntaxKind.GlobalStatement` follows the [common invisible-wrapper rule](../../../agents/formatter-common-rules.md#structural-layout): unchanged baseline, no independent formatting or registration, supported children remain reachable.

It adapts `Statement` to `CompilationUnit.Members` through `MemberDeclarationSyntax`. In valid parsed source, `AttributeLists` and `Modifiers` are empty; all visible syntax belongs to the statement, including local-function attributes/modifiers.

| Component | Owner |
| --- | --- |
| Entry start, root grouping, boundary comments and level-0 placement | [Compilation unit](compilation-unit.md) |
| Statement interior | Statement and child owners |
| Traversal and neutral context | [Rewriter/context infrastructure](../../../agents/formatter-architecture.md) |

## Contexts

Apply the [all-host and compiling-source defaults](../foundation.md):

- Wrappers occur directly in compilation units, not namespaces/types.
- Regular-source top-level declarations/local functions can be wrapped statements; script root fields/methods are direct members, outside this scope. Script-block locals retain their statement owners.
- A valid final script expression may omit its semicolon. Preserve the omission; a missing token alone does not imply malformed source.

## Owner-Separated Examples

Before:

```csharp
    { System.Console.WriteLine("hello"); }
```

After (wrapper alone; unchanged):

```csharp
    { System.Console.WriteLine("hello"); }
```

After (compilation-unit placement alone):

```csharp
{ System.Console.WriteLine("hello"); }
```

Before (child-only; root already placed):

```csharp
{ System.Console.WriteLine("hello"); }
```

After (block only; also the original input's composed result):

```csharp
{
    System.Console.WriteLine("hello");
}
```

## Coverage Obligations

Apply the [global test contract](../test-contract.md) through existing root, child and context tests:

- Shared level-0 baseline despite authored indentation; nested blocks add only their own levels. Include tabs, custom indent sizes and configured EOLs.
- Root-only, wrapper-unchanged, child-only and one-fix composed results; supported descendants beneath preserved unsupported interiors.
- Regular-source declarations, expressions, control flow, attributed local functions and nested blocks; script statements, omitted final semicolon and direct-field/method distinctions.
- Owner-specific comments/directives; preserved disabled text, literals, order, root grouping and final-newline presence.
- Child width decisions after context resolution; no wrapper reductions or ineffective diagnostics. Compilation safety, generated-code handling and second-pass stability.

Existing fixtures do not establish reviewed/passing coverage. Outstanding owners: local declarations [#185](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/185), expression statements [#196](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/196), local functions [#132](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/132), root placement [#271](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/271).

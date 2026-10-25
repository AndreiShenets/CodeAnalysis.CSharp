# GlobalStatementSyntax

Agreed in [#305](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/305). This retained contract defines delegation; executable coverage remains subject to the [formatter workflow](../../../../.agents/skills/formatter-workflow/SKILL.md) and [source authority](../index.md#sources-and-status).

## Invisible Wrapper

`SyntaxKind.GlobalStatement` is an [invisible wrapper](../../../../GLOSSARY.md). Apply the [common invisible-wrapper rule](../../../agents/formatter-common-rules.md#structural-layout).

`GlobalStatementSyntax` derives from `MemberDeclarationSyntax` so its `Statement` child can appear in `CompilationUnit.Members`. Its `AttributeLists` and `Modifiers` are always empty in valid parsed source. Attributes and modifiers of a wrapped local function belong to that statement. The wrapper contributes no independent tokens or layout boundaries.

| Component | Owner |
| --- | --- |
| Entry start, root grouping, boundary comments and level-0 placement | [Compilation unit](compilation-unit.md) |
| Statement tokens, attributes, expressions, headers, bodies and interior trivia | Statement and its respective child owners |
| Traversal and neutral structural context | Rewriter/context infrastructure under the [architecture guidance](../../../agents/formatter-architecture.md) |

No independent formatter or diagnostic registration is required. The wrapper adds no indentation, triggers, joins, width reductions, trivia operations, or child-shape reactions. Its child receives the same structural baseline. Missing statement formatting stays with its owner; supported descendants remain reachable. This contract authorizes no deeper observation or subtree shifting.

## Contexts

Apply the same delegation in valid regular source and scripts under the [all-host and compiling-source defaults](../foundation.md). Wrappers are direct compilation-unit members, not namespace/type members.

Regular-source top-level declarations and local functions can be wrapped statements. Script root declarations/functions can instead be direct fields/methods; those are outside this wrapper's scope. Declarations and local functions inside script blocks retain their actual statement owners. A valid final script expression may omit its semicolon; preserve that omission rather than treating every missing token as malformed source.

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

For child-only formatting, start with the root placement already correct.

Before:

```csharp
{ System.Console.WriteLine("hello"); }
```

After (block formatting alone; also the composed result for the original input):

```csharp
{
    System.Console.WriteLine("hello");
}
```

## Coverage Obligations

Use the [global test contract](../test-contract.md) at the existing root, child and context seams; no no-op formatter is needed for testing.

- Verify the wrapper and statement share level 0 regardless of authored indentation; nested blocks add only their own levels. Include tabs/custom indent sizes and configured EOLs through actual owners.
- Distinguish root-only placement, unchanged wrapper behavior, child-only formatting and one-fix composition. Preserve unsupported statement interiors while reaching independently supported descendants.
- Cover valid regular-source declarations, expression statements, control flow, attributed local functions and nested blocks. Cover script statements and a final expression without a semicolon; distinguish direct script fields/methods from wrappers.
- Exercise boundary comments/directives and protected interior trivia through their owners; preserve disabled text, literals, code order, root grouping and final-newline presence.
- Verify child width decisions use resolved context without wrapper-specific reductions or ineffective diagnostics. Apply compilation safety, generated-code handling and second-pass stability through existing analyzer/fixer tests.

Existing fixtures are evidence, not proof of reviewed or passing coverage. Coverage preparation and implementation follow their own review checkpoints. Outstanding local-declaration, expression-statement and local-function work remains with [#185](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/185), [#196](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/196) and [#132](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/132), respectively; root placement remains with [#271](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/271).

# NamespaceDeclarationSyntax

Behavior agreed in [definition issue #178](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/178), grilling Q1–Q7. Session completion and delivery scope still await the maintainer's final confirmation. This contract does not authorize implementation or establish the sibling [FileScopedNamespaceDeclaration #179](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/179) contract.

## Scope And Ownership

`SyntaxKind.NamespaceDeclaration`: block namespaces in every valid host, including nested namespaces. Preserve namespace form, names, entry order, and all tokens.

| Component / boundary | Owner |
| --- | --- |
| Declaration start and separation from siblings | Containing compilation unit or namespace |
| `namespace` / name boundary | Namespace; name interior remains delegated |
| Name / `{`, `{` / first entry, last entry / `}`, empty interior | Namespace |
| Direct extern aliases, usings, and members | Namespace places entry starts and intervening boundary trivia; interiors remain delegated |
| Optional `;` after `}` | Namespace |

The body is not a `BlockSyntax` child. Namespace owns its braces directly. Attributes on member declarations belong to those children; their first token is the member start. There is no namespace-owned attribute section, parameter list, base list, or constraint section in valid code.

Apply [common defaults](../../../agents/formatter-common-rules.md), [foundation](../foundation.md), and [shared attachment/comment rules](../attachment-and-delimiters.md). Implementation ownership follows [architecture guidance](../../../agents/formatter-architecture.md), not historical contextual-observation permissions. Placing a child changes its start, not its entire subtree; supported children format through their own owners.

## Header, Body, And Baselines

The declaration baseline **D** is the structural level supplied by the containing owner for `namespace`. The header spans `namespace` through the name's last token; the body spans `{` through `}`. Physical breaks inside those spans count, including comments and direct-child interiors. Exterior trailing comments are outside those spans.

- Preserve authored keyword/name separation. A separated name starts at D + 1; successive breaks and protective trivia add no levels. Remove structural blank lines at this owned header boundary. Name interiors remain delegated.
- No boundary is selected for whitespace-only joining. Preserve already-inline spacing.
- Require `{` below the header at D when the header or body is multiline, the body contains any direct extern alias, using, or member, or shared comment placement requires separation. Preserve authored header/body separation and remove structural gaps at that boundary.
- Each direct entry starts on its own line at D + 1. A nonempty body's `}` starts on its own line at D.
- Compact comment-free empty braces stay compact, including when moved below a multiline header. Authored multiline empty braces never collapse.

This maps the [common braced-body placement rule](../../../agents/formatter-common-rules.md#structural-layout), which applies to every BlockSyntax host without exclusions. [BlockSyntax](block.md#accepted-layouts-triggers-and-canonical-shape) owns interior shape while its host performs the common placement rule. Namespace combines those responsibilities because its body is not a separate block child. The mapping does not transfer BlockSyntax's width trigger to namespace.

### Continued name and intact empty body

Before:

```csharp
namespace

Example.Services { }
```

After:

```csharp
namespace
    Example.Services
{ }
```

## Entries, Sections, And Trivia

Consecutive nonempty sections are extern aliases, usings, then members. Require at least one blank line between sections; missing sections add no extra gaps. Within import sections, require separate entry lines without adding per-entry blank lines. Preserve larger authored gaps.

Between members, apply the common statement/declaration spacing rule: require a blank line when either entry is multiline or a class declaration; otherwise a line break suffices. This rule adds no gaps at container edges.

Apply [braced-body boundary trivia](block.md#blank-lines-comments-and-directives), substituting direct namespace entries for statements and retaining the required section/member gaps above:

- Remove structural brace-edge gaps; preserve internal entry grouping subject to required minimum spacing.
- Standalone interior comments use D + 1, including before `}` and in otherwise empty bodies.
- Trailing comments stay with their token or entry, including `{`. Multiline internal comments require following code below them under shared comment-placement rules.
- Preserve directive partitions, directive bytes, disabled text, documentation interiors, comment order, and shared comment-indentation behavior. Required entry spacing through trivia follows the common rules.
- A compact single-line comment-only body may remain compact regardless of width. Multiline comment-only bodies follow the same structural shape and trivia rules as other multiline namespace bodies.

### Namespace-owned entry placement

Before:

```csharp
namespace Example { using System; using System.Collections.Generic; struct A { } struct B { } }
```

After:

```csharp
namespace Example
{
    using System;
    using System.Collections.Generic;

    struct A { }
    struct B { }
}
```

Only namespace-owned boundaries change here. Child interiors remain delegated; composed child formatting follows those children's contracts.

## Optional Semicolon

Preserve a present post-brace semicolon and its authored inline versus standalone placement. Never insert or remove it. A standalone semicolon and its guarding standalone comments use D. Remove intervening structural blank lines, retaining shared protective-trivia and comment-placement rules. No joining or width-driven movement is selected.

Before:

```csharp
namespace Example
{
}

        ;
```

After:

```csharp
namespace Example
{
}
;
```

## Triggers And Width

Namespace has **no width trigger or width fallback**. Overlength alone moves neither name, body, nor closing brace, including in comment-only bodies. This supersedes the proposed Q7 width sequence. Authored name continuation remains accepted with the placement above.

Owned structural placement, indentation, configured EOLs, comment placement, and required gaps still trigger corrections. Apply required parent placement and independently supported child formatting, then reconcile actual child-induced multiline shape with the namespace's required body placement. Child owners retain their own width rules; namespace adds no width request or name-interior splitting.

With `max_line_length = 32`, width alone leaves this unchanged:

Before:

```csharp
namespace Example.Application.Services { }
```

After:

```csharp
namespace Example.Application.Services { }
```

## Future Test Preparation

Follow current [formatter workflow](../../../../.agents/skills/formatter-workflow/SKILL.md) and [source authority](../index.md#sources-and-status), not a Cartesian test matrix. No namespace tests are approved by this definition session.

Focused claims: direct entry/section placement and member spacing; header/body multiline coupling; compact versus authored-multiline empty bodies; authored name continuation; owned brace-edge/comment placement; optional semicolon placement; absence of width actions, including comment-only bodies; structural baselines in nested contexts; and namespace-only placement versus composed child formatting.

Use existing Verify fixtures and shared trivia/configuration coverage. Add distinct ownership or trivia interactions where needed, not permutations of generic mechanics. Existing compilation and stable-fix checks apply. A namespace width suite is unnecessary because there are no namespace width triggers. #258 is not a blocker. Test-diff review and implementation authorization remain separate later steps.

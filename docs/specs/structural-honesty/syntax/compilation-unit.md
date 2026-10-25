# CompilationUnitSyntax

## Syntax Kind And Owned Layout

`SyntaxKind.CompilationUnit` (`CompilationUnitSyntax`), the source-file root. Apply the same direct-entry rules wherever the source is valid under the [all-host default](../foundation.md#all-host-default) and compiling-source safety boundary.

| Component / boundary | Compilation-unit ownership / delegated interior |
| --- | --- |
| Each `Externs` entry (`ExternAliasDirective`) | Place its first token; directive keywords, alias, and semicolon boundaries remain child-owned |
| Each `Usings` entry (`UsingDirective`) | Place its first token, including `global` when present; ordinary, global, static, and alias using interiors remain child-owned |
| First `AttributeLists` entry | Place the assembly/module attribute sequence's first `[` relative to preceding imports or file-leading trivia |
| Inter-attribute-list and final-list / first-member boundaries | Apply [host-owned attribute exterior placement](attribute-list.md#host-owned-exterior-placement); list interiors remain attribute-list-owned |
| Each `Members` entry | Place its first token, including the first `[` of an attributed declaration; the first member after assembly/module attributes follows the attribute-boundary rule above |
| File-leading trivia | Preserve blank-line counts and comment/directive order; normalize owned entry indentation and leading comments under the shared rules |
| `EndOfFileToken` and end-of-file trivia | Preserve; do not introduce a final newline or remove an existing one |

In regular C# source, `Members` can contain `NamespaceDeclaration`, `FileScopedNamespaceDeclaration`, `ClassDeclaration`, `StructDeclaration`, `InterfaceDeclaration`, `EnumDeclaration`, `DelegateDeclaration`, `RecordDeclaration`, `RecordStructDeclaration`, and `GlobalStatement`. Apply entry placement uniformly to all valid member kinds, without a whitelist of child formatters.

A top-level statement is wrapped in a direct [GlobalStatement invisible wrapper](global-statement.md). Place that entry's first token without inspecting or rewriting its wrapped statement's interior. Namespace contents, including types and imports inside a file-scoped namespace, belong to that namespace rather than to the compilation unit. Comments and preprocessor directives are trivia, not additional list entries. The compilation unit has no header, braces, separators, or body terminator; child semicolons and braces stay with their owners.

Shared rules: [foundation](../foundation.md), [attachment and comments](../attachment-and-delimiters.md), and [test contract](../test-contract.md). Use the [glossary](../../../../GLOSSARY.md).

## Pattern Mapping

Apply these existing patterns only to the mapped roles; the root-specific rules below define their parameters and exceptions.

| Existing pattern / source contract | Compilation-unit mapping and differences |
| --- | --- |
| Direct-entry layout in [blocks](block.md#accepted-layouts-triggers-and-canonical-shape) and [class bodies](class-declaration.md#type-body-and-members) | Map statement/member starts to direct extern, using, and member starts. Reuse own-line placement and delegated interiors; use root level 0 instead of body level +1. [Entry placement](#entry-placement-and-baselines) retains the attribute/first-member exception. Brace placement, closing-boundary cleanup, and empty/comment-only-body expansion do not transfer to this unbraced root; [file-edge and grouping rules](#blank-lines-comments-and-file-edges) preserve all root blank-line counts. |
| [Attribute exterior sequences](attribute-list.md#host-owned-exterior-placement) | Reuse the existing compilation-unit sequence contract with H = 0, including accepted compact layouts. The root places only the first list relative to preceding imports; sequence triggers and interior width steps remain with their contracted owners. |
| [Normalize, reconcile, then reduce width](../foundation.md#rewrite-order) | Apply required root placement before child width decisions, reconciling actual child changes and baselines. [Processing and stopping](#triggers-processing-and-stopping) introduce no additional root joins or width fallbacks. |

## Entry Placement And Baselines

All compilation-unit entry starts have structural indentation level **0**. Establish this baseline from the root, not authored whitespace or a preceding child's ending line.

- Each extern-alias directive and using directive starts on its own code line, even when the original shared line fits. Separate successive directives and the following attribute sequence or member; introduce no empty line merely because the section changes.
- Each member starts on its own code line relative to the preceding member or import. An attributed declaration starts at its first attribute list. The declaration owns its subsequent attribute/header boundaries.
- The first assembly/module attribute list starts on its own code line relative to preceding imports. Subsequent lists and the first following member retain the existing attribute-sequence contract, including its accepted short inline layouts. Do not unconditionally separate that first member from the final assembly/module attribute list.
- Preserve child order, attribute partitioning, and authored code-line separation. No compilation-unit boundary opts into joining.
- Moving a child changes only its start boundary, never all lines of its subtree. Independently supported child operations resolve their own internal baselines after that movement.

For assembly/module attributes, the exterior baseline H is 0. The attribute contract's sequence/following-token span, triggers, width order, and EOF preservation apply unchanged. Multiline member interiors and preceding import lines do not independently split the assembly/module attribute sequence.

## Blank Lines, Comments, And File Edges

Preserve the exact number and placement of authored blank or whitespace-only lines at compilation-unit-owned boundaries: between directives, between sections, between members, around boundary comments/directives, before the first content, and after the last content. Preserve file-header spacing. Adding a required code-line break does not insert an empty line. These boundaries are not braced-body structural gaps; child-owned gaps retain their own contracts.

Apply shared [comment ownership](../attachment-and-delimiters.md#comment-ownership) and [standalone comment indentation](../foundation.md#standalone-comment-indentation) at entry boundaries, using level 0 for standalone leading comments. Same-line trailing comments remain attached to the preceding entry; following code starts below them where required. Preserve comment text/order and documentation interiors. Preserve end-of-file trivia, including final standalone comments; EOF is not a closing delimiter requiring comment relocation or gap cleanup. An empty, whitespace-only, or comment/directive-only file has no entry-placement transformation.

Apply shared [directive preservation](../foundation.md#comments-and-directives): preserve directive bytes, terminating EOLs, order, and disabled text. Do not sort imports, move code across directives, or treat directives as indentation levels. Apply configured EOLs and indentation only at owned entry boundaries, preserving blank-line counts and final-newline presence; preserved end-of-file trivia is not an EOL-normalization target.

## Triggers, Processing, And Stopping

1. Correct required entry starts, level-0 indentation, owned comment placement, and configured boundary EOLs. Same-line entries are violations independently of width, entry count, or multiline children.
2. Apply the existing assembly/module attribute exterior and interior cooperation through their owners, after available compilation-unit placement. Reconcile actual child changes and baselines under that contract.
3. Visit independently supported children. Their own contracts determine internal normalization, multiline shape, and width fallbacks; they do not acquire permission to format neighboring root entries or missing namespace boundaries.

Beyond the inherited attribute operations, the compilation unit has no width-driven fallback. Do not split directive names, aliases, declarations, or wrapped statements to shorten an overlong root line. Once required boundaries are correct and contracted child operations are exhausted, preserve unavoidable overlength without an ineffective diagnostic. Parent placement and child composition must converge in one fix and remain stable on the next pass.

## Test Contract

Apply the [global test contract](../test-contract.md), including its boundary matrix. All conditional categories apply; nested/mixed coverage concerns descendants inside root entries, not a nested compilation unit.

- Every ownership-table boundary with absent, single, and multiple entries; imports only, attributes only, members only, and valid combinations. Include empty, whitespace-only, comment-only, and directive-only files, with and without a final newline.
- Ordinary/global/static/alias using variants and extern aliases with valid aliased references. Cover transitions from externs to usings, imports to attributes/members, and members to following members without reordering entries or imposing blank lines.
- Every regular-source member kind listed above, attributed declarations, and valid script-member forms under the same direct-entry rule. Include top-level declarations, calls, control flow, local functions, and nested blocks behind `GlobalStatement` wrappers; use compilation options appropriate to the source kind and entry point.
- Exact zero/one/multiple blank-line and whitespace-only-line preservation at all root gaps, file edges, and around file headers, comments, and directives. Preserve EOF trivia and final-newline presence independently of configured EOLs elsewhere.
- Inline root entries versus already-separated entries; wrong leading indentation, tabs/custom sizes, existing/introduced EOLs, leading comments, trailing comments, documentation, and active-symbol variants with unchanged disabled text.
- Accepted compact assembly/module attribute sequences beside the first member; authored/child-induced sequence splitting, attributes without members, and unrelated member-interior/import breaks that do not trigger splitting. Inherit attribute width stopping/threshold coverage and exercise root separation before attribute width decisions.
- Compilation-unit-only child-start placement versus composed attribute/list/declaration/block results; preserve delegated interiors even when their formatting is malformed but compiling. Include file-scoped/block namespace interiors to prove that root placement does not simulate namespace formatting or shift descendants.
- Short and overlong entries receive the same required root separation. Already-separated unavoidable overlength introduces no root-only diagnostic; independently supported child width rules still apply in the updated context.
- Framework-backed diagnostic/fix and accepted-layout scenarios, compilation/semantic safety, generated-code handling, one-fix composition, and second-pass stability.

## Examples

### Separate imports and members without inserting empty lines

Before:

```csharp
using System; using System.Collections.Generic;
class A { } class B { }
```

After (compilation-unit boundaries only):

```csharp
using System;
using System.Collections.Generic;
class A { }
class B { }
```

### Preserve authored grouping and file-header spacing

Before:

```csharp
// File header.


    using System;

    using System.Collections.Generic;


    class A { } class B { }
```

After (compilation-unit boundaries only):

```csharp
// File header.


using System;

using System.Collections.Generic;


class A { }
class B { }
```

### Retain the accepted attribute / first-member boundary

With default width, the attribute sequence and first-member boundary remain compact; separating the second member does not split that sequence.

Before:

```csharp
[assembly: System.CLSCompliant(true)] class A { } class B { }
```

After (compilation-unit placement and attribute cooperation):

```csharp
[assembly: System.CLSCompliant(true)] class A { }
class B { }
```

### Place top-level wrappers without changing statement interiors

Before:

```csharp
    int value = 1; System.Console.WriteLine(value);
class C { }
```

After (compilation-unit boundaries only):

```csharp
int value = 1;
System.Console.WriteLine(value);
class C { }
```

### Preserve delegated namespace interiors

Before:

```csharp
    namespace First { class A { } class B { } } namespace Second { }
```

After (compilation-unit boundaries only):

```csharp
namespace First { class A { } class B { } }
namespace Second { }
```

# ExplicitInterfaceSpecifierSyntax

Retained unmigrated requirements under [#51](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/51). The [architecture reference](../../../../.agents/skills/formatter-workflow/references/architecture.md#ownership) governs implementation; preserve the required owned results without restoring historical child-request or contextual-observation shortcuts.

## Syntax Kind And Owned Layout

`SyntaxKind.ExplicitInterfaceSpecifier` (`ExplicitInterfaceSpecifierSyntax`): one direct `NameSyntax` child and one terminal `DotToken`. The same internal contract applies in every valid host.

| Host syntax kind | Following direct host token |
| --- | --- |
| `MethodDeclaration` | Method identifier |
| `PropertyDeclaration` | Property identifier |
| `IndexerDeclaration` | `this` |
| `EventDeclaration` | Event identifier |
| `OperatorDeclaration` | `operator` |
| `ConversionOperatorDeclaration` | `operator` |

Apply the shared compiling-source safety boundary; parser acceptance alone does not establish a valid host occurrence.

| Component / boundary | Ownership |
| --- | --- |
| Before the name, including placement of the whole specifier | Host-owned; the name begins the specifier and has no separate internal start boundary |
| Name interior | Delegated to its own syntax kind, including qualified-name dots, generic names, and type arguments |
| Name / terminal dot | Specifier-owned dot placement, indentation, structural gaps, EOLs, and boundary comments |
| Terminal dot / following host token | Host-owned under [the following-token contract](#host-owned-following-token); the specifier does not edit its sibling |
| Subsequent host components and exterior declaration trivia | Their respective owners |

Internal formatting applies even when the rest of the host has no formatting support. The narrowly specified following-token boundary does not prescribe other host-header, body, or declaration-separation behavior.

## Terms And Shared Rules

Use the [glossary's indentation baseline, line-leading code, continuation line, accepted layout, and comment ownership](../../../../GLOSSARY.md). Binding shared rules: [foundation](../foundation.md), [attachment and delimiters](../attachment-and-delimiters.md), and [test contract](../test-contract.md).

### Starting-line baseline

The baseline **B** is the expected structural indentation level of the code leading the specifier's first source line, after available host-owned placement. An inline specifier shares that line's structural level; a line-leading specifier uses its host-established level. Do not measure authored whitespace or the specifier's horizontal column.

For a method at level 1, `void System.IDisposable` gives B = 1. A specifier placed at level 2 below `void` gives B = 2. A separated terminal dot uses **B + 1** in either case. Name-descendant continuation lines, closing tokens, comments, and directives do not reset B or add levels. Moving the whole specifier requires recalculating B before internal normalization.

## Accepted Layouts And Triggers

Preserve whether the terminal dot shares a line with the name or starts on a later line. No specifier boundary opts into code-line joining. Preserve inline horizontal whitespace under the shared rule.

At the name / terminal-dot boundary, correct owned indentation, structural gaps, configured EOLs, and comment placement. Remove blank and whitespace-only lines, including permitted gaps around comments and directives, while retaining separation between previously separated code parts. A separated dot starts at B + 1.

Neither width nor multiline name content introduces a terminal-dot break. A multiline name does not itself require separating the following host token from the dot. Preserve name interiors exactly during specifier-owned operations, including irregular indentation and internal gaps in otherwise compiling syntax; never shift them as a unit. Parent shape reconciliation follows the owning host contract.

## Host-Owned Following Token

Every host in the inventory owns the terminal-dot / following-token boundary. Preserve whether the following identifier, `this`, or `operator` shares the dot's line or starts on a later line. A separately placed following token uses **B + 1**, whether the dot is inline with the name or line-leading itself. A separated dot and separated following token therefore align; successive breaks do not accumulate levels.

Apply shared structural-gap, inline-whitespace, comment, directive, and owned-EOL rules at this boundary. It does not opt into joining or introduce a break for width alone. Any required comment-placement break uses the same B + 1 level.

This is a scoped host-owned operation, including in a host whose other layout is unspecified or unimplemented. It grants no specifier-owned sibling edits and no additional host placement beyond this boundary. Resolve B from the specifier's current structural placement rather than simulating missing host formatting.

## Trivia, Configuration, And Width

Apply shared [comment ownership](../attachment-and-delimiters.md#comment-ownership), [standalone comment indentation](../foundation.md#standalone-comment-indentation), [directive preservation](../foundation.md#comments-and-directives), and [configuration](../foundation.md#configuration) at each owned boundary. Standalone comments guarding the terminal dot precede it on their own line at B + 1. Comments attached to a separately placed following host token use that same level. Same-line trailing comments retain their ownership and exact interiors.

Shared comment-placement corrections may introduce a break before the terminal dot or following host token. Both use B + 1 through their respective owners. These operations change only those boundaries; further parent-owned placement follows the host contract.

No specifier-specific configuration or width-reduction step exists. Relevant line length alone produces no specifier-owned diagnostic; preserve unavoidable overlength without an ineffective fix. Full-line width and shared configuration still apply to host operations under their owning contracts.

## Method Cooperation

The [reviewed method tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/MethodDeclaration/) own the specifier's start and the following method identifier. Its width sequence keeps an initially same-line specifier/identifier component together when moving it; authored separation remains preserved. There is no width fallback before or after the terminal dot. Broader specifier normalization and continued-specifier offsets remain [#51](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/51), outside that migration's reviewed scope.

After method-owned specifier movement, recalculate B and normalize the separated dot and identifier against B + 1. Attached type-parameter and parameter lists inherit the identifier's resolved level under their owning contracts, not the qualifier's start level or a descendant's final-token line. Detached lists keep their existing host-owned baselines. Constraint-section and body baselines remain governed by the method contract.

Required internal or following-token corrections can change physical header shape. Reconcile method-owned attributes, constraint-section placement, body/arrow placement, eligible parameter-opener joining, and affected child baselines in the same fix before another width decision. Parent-requested and independently initiated normalization must agree and be stable on a second pass. This cooperation enables no name-interior formatting or other host-header rules.

## Test Contract

Apply the [global test contract](../test-contract.md), including its boundary matrix. All conditional categories apply.

### Additional Required Cases

- Every valid host in the inventory, including nested declarations and hosts without broader formatting support. Distinguish compiling operator/conversion occurrences from parser-only acceptance.
- Inline specifiers and line-leading continued specifiers; internal dot separation, exterior following-token separation, and both together. Dot and following token use B + 1 independently, without accumulating levels.
- Name-originating multiline content in qualified, alias-qualified, and generic names. Preserve delegated interiors exactly; neither the final descendant line nor its authored indentation resets B or introduces a dot break.
- Shared boundary-gap, comment/directive, configuration, and EOL permutations at the internal and host-owned following-token boundaries. Standalone punctuation guards, trailing multiline comments, leading-comment corrections, and mixed sequences use the owning part's level without adding levels.
- Preserve host-owned specifier starts, other header/body components, and exterior trivia when only the internal or following-token boundary is normalized. Label kind-only and host-composed results separately.
- Width-only overlength introduces no specifier-internal or following-token break. Cover full-line pressure and normalized indentation, with stable unavoidable overlength.
- Method composition before and after whole-specifier width movement, changed B for already-separated dots/identifiers, attached and protected-detached lists, attributes, constraints, block/expression bodies, and valid semicolon-only explicit implementations. Preserve the method's width order and stopping conditions; independent and parent-requested results converge in one fix.

## Examples

### Inline specifier with a separated dot

Before:

```csharp
class C : System.IDisposable
{
    void System.IDisposable

.Dispose()
    { }
}
```

After (specifier-owned boundary only; host body placement already established):

```csharp
class C : System.IDisposable
{
    void System.IDisposable
        .Dispose()
    { }
}
```

### Continued specifier, separated dot, and separated identifier

Before:

```csharp
class C : System.IDisposable
{
    void
        System.IDisposable
.
Dispose()
    { }
}
```

After (specifier and host-owned following-token boundaries):

```csharp
class C : System.IDisposable
{
    void
        System.IDisposable
            .
            Dispose()
    { }
}
```

### Continued specifier with an inline dot

Before:

```csharp
class C : System.IDisposable
{
    void
        System.IDisposable.
Dispose()
    { }
}
```

After (host-owned following-token boundary):

```csharp
class C : System.IDisposable
{
    void
        System.IDisposable.
            Dispose()
    { }
}
```

### Delegated name continuation does not reset the baseline

Before:

```csharp
class C : System.IDisposable
{
    void
        System.
            IDisposable.
Dispose()
    { }
}
```

After (host-owned following-token boundary; name interior unchanged):

```csharp
class C : System.IDisposable
{
    void
        System.
            IDisposable.
            Dispose()
    { }
}
```

### Following-token alignment in another host

Before:

```csharp
interface I
{
    int P { get; }
}

class C : I
{
    int
        I
            .
P => 0;
}
```

After (host-owned following-token boundary only):

```csharp
interface I
{
    int P { get; }
}

class C : I
{
    int
        I
            .
            P => 0;
}
```

### Multiline comment at the internal boundary

Before:

```csharp
class C : System.IDisposable
{
    void System.IDisposable /* interface
                               explanation */ .Dispose()
    { }
}
```

After (specifier-owned boundary only):

```csharp
class C : System.IDisposable
{
    void System.IDisposable /* interface
                               explanation */
        .Dispose()
    { }
}
```

### No terminal-dot width fallback

At `max_line_length = 25`, the method-name component is already continued and its empty parameter list has no width-only chopping step. The 36-character name line remains overlong; these boundaries provide no further width fallback.

Before:

```csharp
class C : System.IDisposable
{
    void
        System.IDisposable.Dispose()
    { }
}
```

After (unchanged, no ineffective diagnostic):

```csharp
class C : System.IDisposable
{
    void
        System.IDisposable.Dispose()
    { }
}
```

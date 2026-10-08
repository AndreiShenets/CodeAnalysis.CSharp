# ConstructorInitializerSyntax

## Syntax Kinds And Owned Layout

`SyntaxKind.BaseConstructorInitializer` and `SyntaxKind.ThisConstructorInitializer` (`ConstructorInitializerSyntax`) in [constructor declarations](constructor-declaration.md). The same layout contract applies to `base` and `this`; formatting preserves the target keyword and arguments.

| Boundary | Ownership |
| --- | --- |
| Signature / initializer start (`:`) | Constructor-owned placement and boundary trivia |
| `:` / `base` or `this` | Initializer-owned joining, separation, indentation, and trivia |
| Keyword / argument-list opener | Initializer-owned joining and placement |
| Argument-list interior | [Argument list](argument-list.md): argument starts, separators, closer, and chopping |
| Initializer / body or semicolon | Constructor-owned placement and boundary trivia |

Shared rules: [foundation](../foundation.md), [attachment and delimiters](../attachment-and-delimiters.md), [constructor context](constructor-declaration.md), and [test contract](../test-contract.md).

## Accepted Layouts And Triggers

A short single-line initializer may remain on a single-line signature. Preserve an authored leading colon, and a trailing colon whose keyword already starts below the signature. The constructor requires the keyword below the signature when the preceding signature or initializer is multiline, relevant width reaches initializer placement, or a boundary comment requires separation. An introduced separation uses a leading colon by default.

Apply eligible joining before classification or width: a leading colon joins its separated keyword with one space; the keyword joins a detached argument opener with no separator. Join only when all intervening trivia is whitespace/EOL, including blank lines. Preserve already-inline spacing. A trailing colon never joins a separately placed keyword. Comments, directives, disabled text, and all other non-whitespace trivia protect separation.

The initializer is multiline when its colon and argument-list closer lie on different physical lines after eligible joining; breaks inside arguments, comments, and literals count. The constructor may inspect that shape without rewriting initializer interiors itself. Incorrect owned indentation, EOLs, structural gaps, and comment placement are independent triggers. Comments are not width-free; whole relevant source lines use the shared measurement rules.

## Canonical Shape And Context

- All separately placed initializer components use constructor declaration baseline +1: leading colon, separated keyword, and protected detached argument opener. Do not add an extra level after the colon or after a continued constructor identifier.
- An attached argument opener shares the keyword's expected structural start level. When the initializer is inline on the signature, use that line's resolved header-component baseline, not the keyword's horizontal column or an authored whitespace count. When the keyword is below the signature, use declaration baseline +1.
- Recalculate the argument-list baseline after joining or placement changes. The list's argument starts use opener baseline +1, and its closer uses opener baseline.
- Preserve authored colon/keyword separation behind protective trivia. Remove structural blank lines at owned boundaries without crossing comments/directives or joining protected code lines.
- Do not introduce a keyword/opener break for width. Request argument chopping through the list's contract after constructor-owned body and initializer placement steps.
- A separated initializer includes either a leading colon or a trailing colon with its keyword below the signature. Both require the constructor's expression-body arrow below the initializer, at declaration baseline +1. The initializer does not own that arrow or body.
- Normalize newly leading colon/keyword boundaries after constructor placement before measuring further width. Preserve argument interiors; never shift their descendant lines as a unit.

## Comments And Directives

Same-line comments after the colon or keyword remain attached to that token. Standalone boundary comments accompany the following component at its required baseline. A multiline trailing comment puts following code below its last line. A comment before a leading colon belongs to the constructor-owned initializer-start boundary; a comment after the colon belongs to the initializer and never moves across it to enable joining.

Use shared standalone-comment indentation for owned standalone comments, preserving code-attached comment interiors and all comment ordering. Colon-guarding standalone comments align with the colon. The initializer argument list owns comments after its opener and before its closer. Comments/directives prevent joining but do not automatically preserve adjacent structural gaps. Directives, their terminating EOLs, and disabled text remain exact.

## Test Contract

Applies full global matrix: Yes. Always require accepted/no-diagnostic, diagnostic-plus-fix, framework-backed compilation safety, and one-fix/second-pass stability. Trivia, nested/mixed, configuration, unsupported boundaries, directives, and comment-placement categories all apply.

- `base` and `this`, with empty/nonempty lists, both colon placements, authored leading-colon joining, and protected keyword/opener separation.
- Zero/one/multiple blank lines at each boundary; no inline-spacing-only diagnostics; caller-specific one-space/zero-space joins before trigger calculations.
- Multiline signature, multiline initializer arguments/comments/literals, width-driven placement, and otherwise short inline acceptance; preserve a trailing colon with an already-separated keyword.
- Flat initializer indentation after continued names/modifiers; inline versus separated keyword baselines; attached and protected detached openers and list-relative offsets.
- Every colon/keyword/opener comment boundary, adjacent mixed comments, comments guarding punctuation, exact directive EOLs and disabled text, active preprocessor branches, and child literal/expression preservation.
- Parent-requested versus independent normalization, body-before-initializer-before-arguments width steps, required leading arrows after both separated-colon forms, full-line suffixes, and stable unavoidable overlength.
- Configured tabs/custom indentation and EOLs, inferred/fallback settings, width thresholds, and constructor body/semicolon baseline independence.

## Examples

### Join leading colon and detached argument opener

Before:

```csharp
class C
{
    public C()
        :
        base
        ()
    { }
}
```

After:

```csharp
class C
{
    public C()
        : base()
    { }
}
```

### Preserve an authored trailing colon

Before:

```csharp
class C
{
    public C() :
base() { }
}
```

After:

```csharp
class C
{
    public C() :
        base()
    { }
}
```

### A comment protects colon/keyword separation

Before:

```csharp
class C
{
    public C()
        : /* explanation */
base()
    { }
}
```

After:

```csharp
class C
{
    public C()
        : /* explanation */
        base()
    { }
}
```

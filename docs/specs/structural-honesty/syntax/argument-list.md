# ArgumentListSyntax In Constructor Initializers

## Syntax Kind And Owned Layout

`SyntaxKind.ArgumentList` (`ArgumentListSyntax`) with a [constructor initializer](constructor-initializer.md) parent. This contract specifies initializer-hosted lists; placement and cooperation in other hosts require their own contracts.

| Boundary | Ownership |
| --- | --- |
| Keyword / `(` | Initializer-owned placement and eligible joining |
| After `(` / first argument | List-owned start placement, breaks, and trivia |
| Each argument | List-owned start; complete argument interior delegated |
| Argument / comma / following argument | List-owned separator placement and boundary trivia |
| Last entry / `)` | List-owned closing placement and boundary trivia |
| Following body or terminating punctuation | Constructor-owned |

Shared rules: [foundation](../foundation.md), [attachment and delimiters](../attachment-and-delimiters.md), and [test contract](../test-contract.md). Inherit the parameter list's [triggers and empty-list rules](parameter-list.md#accepted-layouts-and-triggers), [internal boundaries](parameter-list.md#canonical-boundaries), and [comment table](parameter-list.md#comments-and-directives), substituting arguments for parameters. Parent-specific placement and cooperation follow this contract.

Named-argument prefixes, `ref`/`in`/`out` syntax, declarations inside arguments, expression syntax, and descendant literal/comment contents are argument interiors. Moving an argument changes its start boundary, not its descendant indentation. Independently supported descendants retain their own formatting contracts.

## Accepted Layouts And Triggers

Apply the inherited list triggers. A multiline preceding constructor signature alone does not expand a short initializer argument list.

Measure complete source lines intersecting the opening-through-closing-parenthesis span, including prefixes, suffixes, and comments after parent joining and normalized indentation. Equality fits; tabs and UTF-16 width follow the foundation. Incorrect owned indentation, EOLs, structural gaps, and comment placement independently require correction.

## Canonical Boundaries

The initializer establishes the opener's expected structural level. Never measure its horizontal column or incorrect authored indentation. An attached opener shares its keyword's structural start level; a protected detached opener uses the initializer continuation level. The constructor/initializer contract establishes whether that keyword is inline or separated before list normalization.

Apply the inherited internal boundaries using that baseline and preserving initializer-owned opener placement. Argument interiors remain delegated.

## Comments And Directives

Apply every row of the inherited [list comment table](parameter-list.md#comments-and-directives), including opener attachment and standalone-comma/closer baselines, plus the [shared directive rules](../foundation.md#comments-and-directives).

## Constructor Cooperation And Width

Parent-requested and independent formatting use the same internal rules and resolved baseline. Follow the [constructor's width order](constructor-declaration.md#triggers-and-right-to-left-width-processing). Recalculate the argument baseline after initializer movement or opener joining; settle resulting header/body requirements before earlier width steps.

Independent list width includes shared prefixes and suffixes even if their text remains overlong after nonempty-list expansion. Once owned normalization is exhausted, remaining overlength must not produce repeated diagnostics. Preserve unavoidable argument-interior overlength without inventing additional descendant splits or shifting whole expressions.

## Test Contract

Apply the [global test contract](../test-contract.md). All conditional categories apply; additionally require one-application composition.

- Empty/nonempty and single/multiple arguments; authored/width-required multiline shape; already-expanded and protected detached openers; short arguments after multiline constructor signatures.
- Every boundary with inline placement, ordinary breaks, zero/one/multiple blank/whitespace-only lines, and correct/incorrect structural indentation. Standalone commas and their guarding comments retain separation.
- Opener-attached comments, all inherited comment-table rows, adjacent comment sequences, multiline comment indentation and exact interiors, directive partitions/EOLs/disabled text, and active branches under relevant symbols.
- Ordinary/named/ref/in/out arguments and representative nested expressions/literals as opaque interiors; argument-internal multiline triggers without a subtree indentation shift.
- Constructor/initializer/list baseline changes after joining and width steps, continued names, both colon placements, leading-arrow/body consequences, and independent-versus-parent consistency.
- Width limits minus one/equal/plus one; normalized indentation, tabs/custom sizes, UTF-16, shared prefixes/suffixes and comments, empty-list non-expansion, unavoidable overlength and exhausted stable fixes.
- LF/CRLF/CR, configured/inferred/invalid-setting behavior, malformed/generated-code boundaries, and preservation in other argument-list hosts while independently supported descendants retain their rules.

## Examples

### Initializer-owned placement and list-owned expansion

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

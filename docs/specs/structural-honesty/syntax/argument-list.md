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

Shared rules: [foundation](../foundation.md), [attachment and delimiters](../attachment-and-delimiters.md), and [test contract](../test-contract.md). Use the same internal structural rules as [parameter lists](parameter-list.md), substituting arguments for parameters, under the ownership and host scope above.

Named-argument prefixes, `ref`/`in`/`out` syntax, declarations inside arguments, expression syntax, and descendant literal/comment contents are argument interiors. Moving an argument changes its start boundary, not its descendant indentation. Independently supported descendants retain their own formatting contracts.

## Accepted Layouts And Triggers

A nonempty list expands when its parentheses are on different physical lines or applicable full-line width exceeds the configured limit. Physical breaks inside arguments, comments, or literals count. Argument count, comments alone, and a multiline preceding constructor signature are not independent expansion triggers. Short single-line lists remain single-line.

Lists with no arguments, including those containing comments/directives, preserve their authored single-line or multiline shape. Width alone does not expand them. In a multiline empty list, remove structural gaps and align the closer without joining the parentheses. Preserve horizontal whitespace on boundaries that stay inline.

Measure complete source lines intersecting the opening-through-closing-parenthesis span, including prefixes, suffixes, and comments after parent joining and normalized indentation. Equality fits; tabs and UTF-16 width follow the foundation. Incorrect owned indentation, EOLs, structural gaps, and comment placement independently require correction.

## Canonical Boundaries

The initializer establishes the opener's expected structural level. Never measure its horizontal column or incorrect authored indentation. An attached opener shares its keyword's structural start level; a protected detached opener uses the initializer continuation level. The constructor/initializer contract establishes whether that keyword is inline or separated before list normalization.

- Preserve the parent's opener placement.
- In an expanded nonempty list, start each argument on its own line at opener baseline +1; put `)` on its own line at opener baseline.
- Preserve argument interiors exactly at this ownership level. Sibling arguments align; breaks do not accumulate indentation.
- Remove structural blank/whitespace-only lines after the opener, between arguments, and before the closer. Preserve comment/literal/disabled-text interiors and directive bytes.
- Preserve whether a comma follows an argument inline or starts on a separate line. A standalone comma uses argument indentation, and its guarding comments precede it at that baseline. The following argument starts on a new line in an expanded list.
- Preserve all inline horizontal spacing, including before trailing comments. Introduced breaks use the configured or inferred EOL and have no trailing whitespace; configured owned existing EOLs also normalize.
- Do not join argument/comma/closer code lines. Empty-list parentheses retain their authored separation.

## Comments And Directives

| Position | Placement |
| --- | --- |
| Same-line comment after `(` | Stays with the opener, with exact code-attached interiors and spacing |
| Same-line comment after an argument or comma | Stays with that argument/token |
| Standalone comment before/between arguments | Accompanies the following argument at argument indentation |
| Standalone comment guarding a comma | Own line before comma, at argument indentation |
| Standalone comment after the last argument | Own line immediately before `)`, at closer indentation |
| Standalone comment in an empty multiline list | Accompanies `)` at closer indentation |

Use shared standalone-comment indentation for standalone comments, preserving exact code-attached interiors and mixed-comment ordering. Opening-token attachment takes precedence over association with the first argument. Comment kind alone does not force expansion; physical line span and width still apply. Preserve directives exactly, including terminating EOLs against configured settings, and preserve disabled text. Comments and directives do not automatically protect adjacent structural gaps.

## Constructor Cooperation And Width

Parent-requested and independently initiated argument-list formatting use the same rules and resolved structural baseline. Constructor width processing settles body and initializer placement before requesting argument chopping, then processes constructor parameters and the name only if still needed. Recalculate the argument baseline after initializer movement or opener joining; settle resulting constructor header/body requirements before considering earlier width steps.

Independent list width includes shared prefixes and suffixes even if their text remains overlong after nonempty-list expansion. Once owned normalization is exhausted, remaining overlength must not produce repeated diagnostics. Preserve unavoidable argument-interior overlength without inventing additional descendant splits or shifting whole expressions.

## Test Contract

Applies full global matrix: Yes. Always require accepted/no-diagnostic, diagnostic-plus-fix, framework-backed compilation safety, and one-application/second-pass stability. Trivia, nested/mixed, configuration, unsupported boundaries, directives, and comment placement all apply.

- Empty/nonempty and single/multiple arguments; authored/width-required multiline shape; already-expanded and protected detached openers; short arguments after multiline constructor signatures.
- Every boundary with inline placement, ordinary breaks, zero/one/multiple blank/whitespace-only lines, and correct/incorrect structural indentation. Standalone commas and their guarding comments retain separation.
- Opener-attached comments, all comment-table rows, adjacent comment sequences, multiline comment indentation and exact interiors, directive partitions/EOLs/disabled text, and active branches under relevant symbols.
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

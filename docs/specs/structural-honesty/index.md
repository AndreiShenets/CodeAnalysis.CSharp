# Structural Honesty Specs

## Purpose

This folder collects formatting rules and examples for the structural-honesty formatter under `ASCA0001`.

Binding behavior is specified **per Roslyn syntax kind** under [`syntax/`](syntax/). Each syntax spec defines its owned layout and delegated child boundaries, and references the shared rules it relies on.

Shared, cross-cutting rules (trigger model, comment ownership, leading parts, configuration, test matrix) live in this folder and are binding where a syntax spec references them.

Syntax specs and shared rules prescribe expected behavior directly. ADRs record decision history and rationale; readers must not need to consult an ADR to discover a formatting requirement. Reflect accepted decisions in the binding contracts.

The earlier, family-based specs are kept under [`legacy/`](legacy/) for ideas and examples. They are **not** a source of truth.

## Sources And Status

| Source | Meaning and use |
| --- | --- |
| [Original article](https://github.com/AndreiShenets/AndreiShenets/blob/main/code-style-holy-wars/README.md) | Motivation and visual-design principles: readability, grouping, alignment, and stability under edits. Its examples provide context rather than an exhaustive current formatting contract. |
| [Domain glossary](../../../GLOSSARY.md) | Agreed terminology for this iteration. Defines the concepts used to discuss formatting; detailed rules and implementation decisions belong elsewhere. |
| [Architecture decisions](../../adr/) | Decisions that are hard to reverse and would be surprising without context. They settle conflicts between the other sources. |
| [Syntax specs](#syntax-specs) | **Current and binding.** Each states the agreed accepted layouts, triggers, canonical shape, comment handling, ownership, and test contract for one `SyntaxKind`. |
| [Shared rules](#shared-rules) | Cross-cutting mechanics referenced by syntax specs: trigger model, block model, leading parts, comment ownership, configuration, test matrix. Binding where a syntax spec references them. |
| [Legacy family specs](legacy/) | **Not a source of truth.** Inherited from the earlier family-based iteration. Useful for ideas, examples, and coverage lists to consider when writing a new syntax spec; nothing in them is binding until a syntax spec adopts it. |
| [Legacy Roslynator tests](../../tests/RCS1271FixStructuralHonestyTests.cs) | Historical examples from work in another code-analysis project. Both uncommented and commented-out cases are useful evidence of intended or explored behavior. This file is outside the current solution's test project, and neither its expectations nor its diagnostic markup are binding. |
| [Current solution tests](../../../tests/CodeAnalysis.CSharp.Tests/) | Executable expectations for this repository's implementation. They may contain leftovers from earlier iterations; coverage audits record conflicts and implementation tickets describe the required test migration. |
| [Current implementation](../../../src/) | Evidence of what has been implemented so far. Its supported scope can be narrower than the behavior described in the specs. |

### Confirmed Clarifications For This Iteration

These points have been discussed and accepted. Their confirmation does not validate every other rule or example in the linked files.

- [Accepted layouts and canonical shapes](../../adr/0001-accepted-layouts-with-canonical-shapes.md): author freedom applies to whether a short block expands and to leading-part placements accepted by the owning syntax spec; once a trigger is met, the block takes its single deterministic canonical shape.
- [Structural layout without inline-spacing normalization](../../adr/0002-structural-layout-without-inline-spacing-normalization.md), refined by [explicit boundary joining before layout](../../adr/0003-explicit-boundary-joining-before-layout.md): preserve authored code-line boundaries except at enumerated joins. Join whitespace-only leading-arrow/expression and leading-initializer-colon/keyword boundaries with one space; join method/constructor name/parameter-opener and initializer keyword/argument-opener boundaries with no separator. Generic method opener attachment follows the type-parameter list. Perform eligible joins before multiline/width calculations; any non-whitespace trivia protects separation. Preserve already-inline spacing and separately placed operands of trailing arrows/colons.
- [Accepted layouts and assignment placement](legacy/statements/returns-yields-and-body-expressions.md): a short assigned expression may stay inline or start on an author-selected indented line; an expression that is itself multiline starts below the assignment.
- [Block classification and line length](foundation.md): a block is multiline when its start and end lines differ, including breaks within comments or literals. Line length includes the whole source line, including leading whitespace.
- [Tab width](foundation.md#trigger-model): each tab contributes the effective `indent_size` to line length, wherever it appears; other characters count in UTF-16 code units.
- [Leading parts](attachment-and-delimiters.md): `await`, `return`, and `yield return` belong to the following block's beginning and do not introduce breaks after themselves; combining them as `return await` does not change this.
- [Chains](legacy/expressions/chains.md): the additional single-line expansion condition is a line longer than 80 characters with at least three structural hops. Any multiline part also requires chain expansion. `.`, `?.`, and `!.` have equivalent layout roles and lead continuation lines. A single-line initial call may stay together, but its access still counts; nested chains have independent hop counts.
- [Comment ownership](attachment-and-delimiters.md#comment-ownership): same-line trailing comments stay with their owning token or preceding entry, including the last entry and parameter-list opening-parenthesis comments; standalone comments between entries belong to the following entry.
- [Standalone comment indentation](foundation.md#standalone-comment-indentation): at owned boundaries, shift subsequent nonblank lines by the first line's visual indentation delta, stopping at column zero when deindenting. Adjacent comments beginning on a standalone line move together. Preserve non-indentation text, internal EOLs, blank lines, and unchanged-visual-indent interiors; code-attached trailing comments retain exact interiors.
- [Standalone punctuation comments](attachment-and-delimiters.md#comment-ownership): guarding comments align with punctuation at the baseline required by its owning syntax contract, using shared standalone comment indentation and preserving order and code-line separation.
- [Arrow-attached comments](syntax/arrow-expression-clause.md#comments): multiline comments stay after the arrow for both leading and trailing placements. A leading arrow's expression starts below the comment, one level below the arrow; comments are never moved across the arrow to enable joining.
- [Method declarations](syntax/method-declaration.md): ordinary header continuations align one level below the first token; the `where` section is one level deeper than the method-name component. A leading arrow uses the first-header-token baseline +1; an expression on a later line uses +2. A separated expression after a trailing arrow uses +1. Compact empty bodies never expand merely because the declaration becomes multiline.
- [Standalone method semicolons](syntax/method-declaration.md#semicolon): align with the first header token's indentation baseline, without an additional continuation level. Inline semicolons retain their authored placement and spacing.
- [Method trigger perimeter](syntax/method-declaration.md#trivia-and-trigger-perimeter): multiline detection excludes all trivia after the terminating `}` or `;`, including attached multiline comments. Trailing comment text still contributes to relevant full-line width.
- [Leading comments](attachment-and-delimiters.md#comment-ownership): when a leading comment shares its final line with the following construct's first token, place the construct below the comment at its indentation baseline. This common comment-placement rule is independent of multiline classification.
- [Constraint sections](syntax/method-declaration.md#constraint-section): expand below the preceding header, one clause per line, when preceding header content is multiline, there are more than two clauses, any clause starts on a separate line, or width processing requires expansion. Preserve clause interiors.
- [Explicit-interface method names](syntax/method-declaration.md#header): preserve authored specifier/name separation and inline spacing. Move an initially same-line component together when width requires a continuation; do not introduce a break after the dot solely for width.
- [Expression bodies after expanded sections](syntax/arrow-expression-clause.md): expanded method constraints and separated constructor initializers require `=>` on the body continuation line, one level below the header's first token, including after formatter-introduced separation. Authored and required leading arrows join with a separated expression using one space when only whitespace remains between them. Inline sections retain existing placement choices; comment/directive barriers still apply.
- [Direct-child ownership](foundation.md#rewrite-ownership-and-contextual-observation): kinds may read context but rewrite only owned direct boundaries. Method and constructor declarations cooperate with their hosted [arrow clauses](syntax/arrow-expression-clause.md); [block interiors](syntax/block.md) belong to the block formatter.
- [Whitespace](foundation.md#indentation-and-whitespace): remove header/structural-boundary blank lines, retaining code-line separation except at explicitly permitted joins. Preserve exact statement-group blank-line counts and horizontal whitespace on boundaries remaining inline. Comments and directives do not automatically protect adjacent structural gaps.
- [Directive preservation](foundation.md#comments-and-directives): preserve exact directive formatting, including terminating EOLs despite configured EOL differences; disabled text remains protected.
- [Right-to-left width processing](foundation.md#right-to-left-width-processing): a common rule for all supported constructs. Start with the rightmost eligible structural part, recheck width after each step, and proceed left only as needed. Syntax specs identify the permitted steps; the [method sequence](syntax/method-declaration.md#triggers-and-right-to-left-width-processing) is one application.
- [Method parameter chopping](syntax/method-declaration.md#triggers-and-right-to-left-width-processing): chop a nonempty parameter list before wrapping the method name or return type, then recheck width. Delegated ownership does not permit skipping this step.
- [Parameter lists](syntax/parameter-list.md): internal rules are shared across all hosts; the parent places `(` and establishes its structural indentation level before list normalization. Nonempty lists expand for width or parentheses on different lines. Parameters use the opener's resolved level plus one; `)` uses that level. Independent and parent-requested formatting use the same structural context. Empty lists retain their authored single-line or multiline shape. Remove structural gaps without joining parentheses.
- [Parameter-list comments and separators](syntax/parameter-list.md#comments-and-directives): trailing comments stay with their owning token, including `(`; standalone comments before `)` align with it. Preserve authored standalone commas, inline spacing, and comment/directive barriers.
- [Trailing-comment spacing](foundation.md#indentation-and-whitespace): preserve the authored horizontal whitespace before a same-line trailing comment, including after an opening delimiter; spacing alone never triggers a fix.
- [Blocks in all contexts](syntax/block.md): internal formatting is independent of the parent kind's support. Every direct statement follows the same black-box start/boundary contract; independently supported nested blocks format through their own visits. Parent-owned placement establishes context before comment-only width processing. Unsupported parents retain their boundaries. An overlong single-line comment-only block moves `}` to its own line even when the remaining comment line cannot fit. Comment-free compact bodies retain their protection; exhausted width steps produce no repeated diagnostic.
- [Constructor declarations](syntax/constructor-declaration.md): all valid instance/static, block/expression, extern, and partial forms follow method-like boundaries. Ordinary continuations and initializers use first-header-token baseline +1, even after a continued constructor name; blocks and standalone semicolons use the declaration baseline. Width processes body, initializer placement, initializer arguments, constructor parameters, and constructor name in that order.
- [Constructor initializers](syntax/constructor-initializer.md): multiline signature/initializer or required width separates the initializer keyword from the signature. Introduce a leading colon by default; preserve authored leading colons and trailing colons with separately placed keywords. Separated initializer components share the ordinary continuation level. A separated initializer requires a leading body arrow.
- [Initializer argument lists](syntax/argument-list.md): argument starts, separators, closers, empty-list preservation, comments, and width follow parameter-like structural rules. Initializers place the opener; argument interiors remain delegated. The contextual scope is constructor initializers.

### Using These Materials

Start from the syntax spec for the kind you are working on. Follow its references into the shared rules and the glossary. Consult the legacy specs, the legacy Roslynator tests, and the article for ideas and examples, and treat them as proposals to validate rather than requirements.

When a question about behavior arises, show complete `Before` and `After` code blocks with real line breaks and indentation, as the syntax specs do.

As behavior is confirmed, update the syntax spec and capture the expected result in current executable tests when implementing it. Track implementation tasks and acceptance criteria in GitHub Issues, following the [issue-tracker conventions](../../agents/issue-tracker.md). Additional domain modeling is useful when a case reveals a missing concept or an unclear boundary.

## Syntax Specs

One file per specified `SyntaxKind`, named after the kind in kebab-case. A syntax spec may reference other syntax specs for child kinds and the shared rules below; near-identical kinds may repeat text when that keeps a contract self-contained.

Template sections: syntax kind and owned layout; terms; accepted layouts; triggers; canonical shape; comments; delegated and excluded behavior; test contract; examples.

| Syntax kind | Spec |
| --- | --- |
| `MethodDeclaration` | [syntax/method-declaration.md](syntax/method-declaration.md) |
| `ConstructorDeclaration` | [syntax/constructor-declaration.md](syntax/constructor-declaration.md) |
| `BaseConstructorInitializer`, `ThisConstructorInitializer` | [syntax/constructor-initializer.md](syntax/constructor-initializer.md) |
| `ParameterList` across all hosts | [syntax/parameter-list.md](syntax/parameter-list.md) |
| `ArgumentList` in constructor initializers | [syntax/argument-list.md](syntax/argument-list.md) |
| `ArrowExpressionClause` in methods and constructors | [syntax/arrow-expression-clause.md](syntax/arrow-expression-clause.md) |
| `Block` across all hosts | [syntax/block.md](syntax/block.md) |

## Shared Rules

- [foundation.md](foundation.md): cross-cutting mechanics, trigger model, block model, comment handling, configuration, and fallback order
- [attachment-and-delimiters.md](attachment-and-delimiters.md): shared ownership rules for hosts, attached blocks, leading parts, and comment placement
- [test-contract.md](test-contract.md): global test matrix and coverage obligations
- [exclusions.md](exclusions.md): constructs that are explicitly outside formatter scope

## Legacy Family Specs

Inherited from the earlier iteration and kept for reference only. Each file carries a status banner.

- [legacy/expressions/](legacy/expressions/): chains, invocation-like forms and attached blocks, operators and conditionals, object creation and data shapes, patterns/switch/query
- [legacy/declarations/](legacy/declarations/): signatures and generics, expression bodies
- [legacy/statements/](legacy/statements/): statement headers and guards, returns/yields and body expressions

## Notes

- Confirmed behavior should be reflected consistently in the relevant syntax spec and current executable tests.
- Inherited references to canonical output and MVP describe the earlier iteration unless confirmed above or in a current issue.
- Add a new syntax spec when a `SyntaxKind` is added to `StructuralHonesty.SupportedKinds`; do not extend the legacy tree.

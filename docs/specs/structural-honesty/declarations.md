# Declaration Headers And Terminators

## Applicability And Roles

Apply [foundation](foundation.md), [attachment and comments](attachment-and-delimiters.md), and the [all-host default](foundation.md#all-host-default). The following variants authorize header, body-start, and terminator formatting in every valid containing construct; child support alone does not extend these variants to sibling kinds.

| Variant | Syntax and applicable components |
| --- | --- |
| Method | `MethodDeclaration`: modifiers, return type, optional explicit-interface specifier, identifier, optional type parameters, parameters, optional constraints, block/expression body or bodyless semicolon. Includes abstract, interface, partial, and extern forms. |
| Constructor | `ConstructorDeclaration`: modifiers, identifier, parameters, optional initializer, block/expression body or bodyless semicolon. Includes valid instance/static, extern, and partial defining/implementing forms, interface static constructors, record copy constructors, and explicit constructors in primary-constructor types. No return type, type parameters, or constraints. |
| Type | `ClassDeclaration`, `StructDeclaration`, `RecordDeclaration`, `RecordStructDeclaration`: modifier/keyword prefix, identifier, optional type parameters, primary/positional parameters, bases and constraints, braced body or semicolon-only form, and any optional post-brace semicolon. Includes valid ordinary/generic, partial, file-local, and nested forms. |
| Limited local-function placement | `LocalFunctionStatement`: apply [attribute exterior placement](sequences.md) and [constraint-section placement](constraint-sections.md) only. These operations preserve other header boundaries and body placement; independently supported children retain their own contracts. |

| Type variant | Prefix and parameter role | Explicit base entries / primary-base argument width stage |
| --- | --- | --- |
| Class | `class`; primary parameters | Valid class/interface bases; primary-base calls where valid |
| Struct | `struct`, including valid `readonly`, `ref`, and `readonly ref` modifiers; primary parameters | Interfaces only; skip primary-base arguments |
| Record class | Authored `record` or `record class`; positional parameters | Valid record-class base, primary-base call where valid, and interfaces |
| Record struct | `record struct`, including valid `readonly`; positional parameters | Interfaces only; skip primary-base arguments |

Preserve modifier order, declaration keywords, record spelling, and authored body/terminator form. Each partial declaration formats independently. Formatting does not add language-forbidden components or convert semicolon-only declarations to braced ones. Only authored record members participate in body layout; synthesized members have no source layout, and positional parameters remain list entries.

## Header Spans And Baselines

**D** is the first non-attribute header token's expected structural indentation level, supplied by the containing construct. The declaration-name component is the identifier, together with an explicit-interface specifier for methods. It uses D on the first header line and the specified continuation baseline when continued.

| Variant | First header token | Last header token, choosing the first present alternative |
| --- | --- | --- |
| Method | First modifier, otherwise return type's first token | Last constraint token; parameter-list closer |
| Constructor | First modifier, otherwise identifier | Initializer's last token; parameter-list closer |
| Type | First modifier, otherwise first declaration keyword (`class`, `struct`, or `record`) | Last constraint token; last base-list token; primary/positional-parameter closer; type-parameter closer; identifier |

Classify the normalized first-through-last-token header span after eligible joining. Physical breaks inside children, comments, and literals count. A constructor's preceding signature ends at the parameter closer; a type's header before bases ends at the primary/positional-parameter closer, otherwise type-parameter closer or identifier.

For declaration-multiline attribute placement, observe the first non-attribute header token through the declaration's final token: `}` or `;`, including a present post-brace semicolon. A local function uses its first modifier, otherwise return type, through its terminating `}` or `;`. The braced body span is `{` through `}`. Attributes, documentation, preceding trivia, and trivia after the final token do not make these spans multiline. Their text may still contribute to relevant width under [declaration-bounded measurement](foundation.md#trigger-model).

| Separately placed component | Structural level |
| --- | --- |
| Ordinary header parts: modifiers, keywords, return type, identifier, explicit-interface specifier, detached type-parameter opener, parameter opener protected from joining | D + 1; successive breaks do not accumulate levels |
| Method identifier separated from its explicit-interface specifier | [Specifier following-token variant](leading-parts.md), rather than an additional ordinary continuation |
| Type base starts and constructor initializer components | [Base sequence](sequences.md) / [initializer variant](leading-parts.md): fixed declaration-relative continuation, independent of identifier continuation |
| Constraint-clause starts | [Name-relative section baseline](constraint-sections.md#placement) |
| Braced body start; standalone declaration semicolon | D |
| Body entries and standalone braced-interior comments | [Body baseline + 1](bodies-and-containers.md#braced-entry-layout) |
| Arrow and expression starts | [Arrow placement variant](leading-parts.md), relative to D rather than the last header continuation |

Attached list openers inherit the preceding component's structural start under [delimited lists](delimited-lists.md). A parameter list attached after `>` inherits the type-parameter component's start, not the closer's physical line. Child closers and internal line breaks never establish a new body baseline. Comments add no levels; use the following component's required level for standalone boundary comments and preserve code-attached comment interiors.

## Header Boundaries And Delegation

The declaration owns direct token boundaries and direct-child starts. The containing construct owns declaration separation and the declaration's first start, including its first `[` when attributed. Apply [foundation ownership](foundation.md#rewrite-ownership-and-contextual-observation); placing a child never shifts its descendants as a unit.

| Boundary / interior | Contract |
| --- | --- |
| Inter-attribute-list and final-list / first-header-token boundaries | [Attribute sequences](sequences.md); use the non-attribute declaration span above and H = D, with no continuation level for separated list/header starts |
| Name or type-parameter child / parameter `(` | This declaration joins a separated opener with no space under [whitespace-only joining](foundation.md#whitespace-only-boundary-joining), including primary/positional parameters |
| Name / declaration type-parameter `<` | Preserve authored separation; no joining |
| Other direct header boundaries | Preserve authored code-line separation and inline spacing; normalize owned indentation, EOLs, structural gaps, and comments |
| Return-type interior, including `ref` / `readonly` | Child-owned; [ref variant](leading-parts.md) applies independently of whole-return-type movement |
| Explicit-interface specifier / method identifier | [Specifier variant](leading-parts.md): preserve authored separation; width moves an initially same-line pair together, without inventing terminal-dot splits |
| Parameter/type-parameter interiors, separators, closers, and chopping | [Delimited lists](delimited-lists.md) |
| Type base-list and constructor initializer placement and interiors | [Base sequence](sequences.md) and [leading-part variants](leading-parts.md); placement does not itself chop fitting child lists |
| Constraint starts / clause interiors | [Constraint sections](constraint-sections.md) / [constraint sequence](sequences.md) |
| Body start / braced interior | [Parent body placement](bodies-and-containers.md#parent-owned-body-placement) / [braced entry layout](bodies-and-containers.md#braced-entry-layout) |
| Arrow / expression boundary | [Arrow variant](leading-parts.md); declaration retains clause-start and semicolon ownership |

Join before header classification, multiline triggers, and width; reapply eligible joins after actual child changes and recalculate list baselines. Protective trivia retains a detached opener at the ordinary continuation level. Preserve already-inline spacing. Width never detaches a parameter opener.

At owned header boundaries and between header and body, remove blank/whitespace-only structural lines while retaining authored code-line separation except at selected joins. Preserve delegated child gaps, documentation interiors, and exterior declaration grouping. Shared comment placement may require following code below a trailing multiline comment's final line. A leading-comment correction before the first header token does not independently move the body. Single-line comments do not independently trigger multiline formatting; their text still counts toward width.

Local-function attribute placement changes only inter-list and final-list/header boundaries. Its containing block places only the statement start and does not perform that separation. Local functions do not acquire the declaration opener-joining, header-width, arrow, or body-start variants from this contract.

## Terminators

Apply to every present declaration semicolon in the method, constructor, and type variants, including expression-body terminators, bodyless declarations, and optional post-brace type terminators.

- Preserve inline versus standalone placement and inline spacing. A standalone semicolon stays standalone at D, regardless of header, constraint, initializer, arrow, or expression indentation. It is not a joining boundary or a width fallback. A multiline header alone does not detach an inline semicolon.
- Standalone guarding comments precede `;` at D under shared comment indentation. Same-line comments remain attached to preceding code with exact interiors. Remove owned structural gaps while preserving comment/directive order and code-line separation.
- Apply [trailing-multiline-comment placement](attachment-and-delimiters.md#comment-ownership): `;` starts below the intervening comment sequence's final line at D, including when originally on that final line. Reconcile declaration-multiline attribute placement and applicable arrow triggers in the same fix. Trivia after `;` remains outside declaration-multiline classification.

## Ordered Width Variants

Apply [required normalization and right-to-left stopping](foundation.md#right-to-left-width-processing) before optional width changes: joins, owned indentation/trivia, already-multiline child normalization, required section/base/initializer/body placement, and resulting baselines must be settled. Apply [attribute exterior splitting and cooperation](sequences.md) before these ordinary header/body steps; remeasure because sufficient exterior separation may leave a short body inline.

Each column is an ordered sequence, not interchangeable alternatives. After each actual change, reconcile required parent/child placement, attributes, joins, and changed baselines before measuring again.

| Order | Method | Constructor | Type |
| --- | --- | --- | --- |
| 1 | Move body below header through block/arrow cooperation | Same | Move braced body below header; normalize owned body boundaries |
| 2 | Chop/place whole constraint section | Separate initializer from signature | Chop/place whole constraint section |
| 3 | Expand eligible still-single-line overlong clauses right to left | Chop nonempty initializer arguments | Expand eligible still-single-line overlong clauses right to left |
| 4 | Chop nonempty parameters | Chop nonempty parameters | Separate base list from preceding header |
| 5 | Move name component to D + 1 | Move identifier below modifiers to D + 1 | Chop base entries |
| 6 | Move whole return type to D + 1 | — | Request eligible primary-base argument chopping through direct owners |
| 7 | Split still-inline type parameters, final fallback | — | Chop nonempty primary/positional parameters |
| 8 | — | — | Move identifier component below complete modifier/keyword prefix to D + 1 |
| 9 | — | — | Split still-inline type parameters, final fallback |

Skip absent components, already-performed breaks, empty-list chopping, and stages inapplicable to the variant without reordering. Semicolon-only forms skip body placement; their semicolon adds no fallback. Structs and record structs skip primary-base arguments. Required count/multiline base chopping precedes optional width processing rather than waiting for its width stage.

Method name movement keeps an initially same-line explicit-interface specifier/name pair together, preserves authored specifier/name and type-parameter separation and trivia-protected parameter detachment, and recalculates specifier/identifier offsets and attached-list baselines. Type identifier movement preserves following-list attachment and authored separation. Recalculate name-relative constraints after name movement; declaration-relative bases, initializers, bodies, and semicolons retain their levels. Never create a blank first header line when a return type or identifier is already the first component.

Normalize authored multiline type-parameter lists before width steps; width-only splitting remains the final declared fallback even when analysis starts at the list. Preserve earlier header breaks after later list splitting shortens lines. Normalize required clause joins and multiline interiors before optional width expansion; whole-section placement precedes still-overlong clause interiors, and a sufficient body/section move leaves fitting clauses inline.

Required generic-name attachment, supplied-type-argument normalization, ref-type normalization, and explicit-interface following-token placement precede optional width decisions through their owners. Supplied-type-argument width chopping follows the available eligible host sequence, including method whole-return-type movement and type base placement/chopping/primary-base arguments; it does not preempt a sufficient host move or alter declaration type-parameter ordering. Explicit-interface normalization supplies no additional terminal-dot width fallback.

Stop when affected relevant lines fit or no remaining permitted transformation can help. Preserve unavoidable overlength without ineffective diagnostics or repeated fixes. Overlength confined to a relocated body, trailing comment, unbreakable constraint, or delegated interior does not justify earlier header movement that cannot shorten that line. Introduce no modifier/keyword-prefix splits, additional punctuation movement, opener detachment, or uncontracted child-internal splitting.

## Coverage

Apply the [global test contract](test-contract.md); all conditional categories apply. Require one-fix composition and second-pass stability, distinguishing declaration-only start changes from composed child normalization. Child list, attribute, section, leading-part, and braced-body patterns retain their own coverage obligations.

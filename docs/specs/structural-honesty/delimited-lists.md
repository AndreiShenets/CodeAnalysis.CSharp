# Delimited Lists

## Scope And Profiles

Apply [foundation](foundation.md), [attachment and delimiters](attachment-and-delimiters.md), and the all-host default. These profiles define list interiors, not interchangeable rules for every similarly spelled delimiter.

| Profile | Syntax and eligible hosts | Width-only expansion |
| --- | --- | --- |
| Parameters | `ParameterList`: methods, constructors, destructors, operators/conversions, local functions, delegates, primary constructors, parenthesized lambdas, anonymous methods with lists, extension blocks | Chop a nonempty list at its eligible width step |
| Arguments | `ArgumentList`: every invocation form, explicit/implicit creation, `base`/`this` initializers, primary-base calls | Same as parameters |
| Declaration type parameters | `TypeParameterList`: methods, local functions, classes, structs, interfaces, records, delegates, extension blocks | Final declaration-list fallback, after earlier eligible host steps |
| Supplied type arguments | Ordinary-code `TypeArgumentList`, through its generic-name owner in every valid enclosing use | Apply [supplied-type width order](#supplied-type-width-order) |
| Omitted type arguments | A list containing only `OmittedTypeArgument` entries | Never expand for width; use [omitted-only lists](#omitted-only-lists) |
| Attributes | `AttributeList` interiors in every valid attributed host; exterior eligibility and placement follow [attribute sequences](sequences.md#attribute-sequences) | Apply [attribute width order](sequences.md#attribute-width-order) |

Bracketed parameter/argument lists, function-pointer parameter lists, and attribute argument lists are distinct syntax, not applications of the parameter/argument profiles. Simple lambdas have no parenthesized list. Preserve omitted anonymous-method and creation lists; never introduce syntax. Omitted type arguments are valid zero-width entries, not empty lists or missing syntax.

The [using-directive exclusion](exclusions.md#using-directives) protects complete interiors, including generic names and supplied type arguments. [Documentation preservation](foundation.md#comments-and-directives) likewise protects generic names and `cref` type-argument lists, including extension-member references regardless of delimiter spelling. Apply compiling-source safety, not parser acceptance alone.

## Interior Ownership And Baselines

| Boundary | Owner |
| --- | --- |
| Preceding component / opener start | Enclosing owner; [generic-name attachment](leading-parts.md#generic-name-attachment) owns identifier / supplied-type `<` |
| Opener / first entry; each entry start | List; complete entry interior remains delegated |
| Entry / comma / following entry | List |
| Last entry or existing trailing comma / closer, including closer placement | List |
| After closer and following code | Enclosing owner |
| Attribute target start and target / first attribute | Attribute list; target identifier / colon interior remains delegated |

Let **B** be the opener's expected structural level after available parent placement and joining. The list applies relative offsets; its opener's exterior start is not a list-owned correction.

| Profile/context | B |
| --- | --- |
| Attached parameter opener | Start level of the preceding component: name or type-parameter child, not that child's final-token line |
| Detached parameter opener in method, constructor, class, struct, or record headers | Declaration baseline +1, the flat header continuation |
| Attached argument opener | Start level of invoked expression, creation type or `new`, initializer keyword, or primary-base type |
| Preserved detached argument opener | Ordinary host continuation, normally host start +1; initializer and primary-base exceptions follow [leading parts](leading-parts.md#constructor-initializers) |
| Attached declaration type-parameter opener | Start level of preceding declaration-name component or extension keyword |
| Detached declaration type-parameter opener | Declaration baseline +1, independent of earlier header breaks |
| Supplied-type opener | Level established by [generic-name attachment](leading-parts.md#generic-name-attachment) |
| Attribute opener | Attributed host's start level H under [attribute sequences](sequences.md#attribute-sequences) |

An explicit-interface method's attached parameter/type-parameter opener inherits the identifier's resolved level under [partial separation](leading-parts.md#partial-separation), not the qualifier's start. Other parameter hosts retain their parent-established opener context. The list introduces no opener joining or detachment; declaration type-parameter detachment is not supplied-type-argument detachment.

## Triggers And Measurement

- An ordinary nonempty list is multiline exactly when opener and closer occur on different physical lines. Breaks inside delegated entries, targets, comments, or literals count through that span. Every multiline list takes its expanded shape, including a single-entry list, even if it would fit inline.
- A fitting single-line list stays inline unless an owned structural/comment correction requires separation. Width expansion follows the profile's eligible step. Entry count, opener detachment alone, and multiline content outside the delimiter span are not triggers; comments have no additional presence/kind trigger.
- Correct owned indentation, gaps, comment placement, and configured EOLs independently of width. Apply shared trivia preservation rather than inline-space normalization.
- Measure current full source lines intersecting opener through closer, after available placement, joins, required normalization, and each width step. Use the [shared width convention and declaration bounds](foundation.md#trigger-model). Overlength moved onto unrelated lines does not expand the list.

### Empty parenthesized lists

Parameter and argument lists with no entries retain authored single-line or multiline shape, including comment-containing lists. Preserve a single-line interior's whitespace; width alone never expands it. In multiline form, place the closer at B and remove structural gaps without joining parentheses. Standalone interior comments accompany the closer at B; opener-attached comments retain their opener ownership. Directives and disabled text remain protected.

## Expanded Shape And Deliberate Variants

Keep the enclosing owner's opener placement. Start every entry on its own line at the entry level below; put the closer on its own code line at B. Preserve whether each comma remains beside its preceding entry or starts on a later line. A standalone comma and its guarding standalone comments use the entry level; the following entry starts on a separate line. No entry/comma boundary joins code lines.

| Profile | Entry level | Structural gaps and grouping |
| --- | --- | --- |
| Parameters, arguments, declaration type parameters, ordinary supplied types | B +1 | Remove gaps after opener, between entries/separators, and before closer; retain separated code lines |
| Attributes without target, or target inline with `[` | B +1 | Use attribute grouping below |
| Attributes with author-separated target | Target at B +1; entries/standalone commas at B +2 | Use attribute grouping below |

Apply shared comment ownership with these levels: opener-trailing comments stay with the opener rather than the first entry; standalone comments before/between entries accompany the following entry; final standalone comments precede the closer at B. A target's standalone leading comments use its target level. Shared comment-required code separation applies even when following code currently shares a multiline comment's final line.

Entry interiors include parameter attributes/modifiers/types/defaults, type-parameter attributes/variance/identifiers, complete argument syntax (including named/ref/in/out and declaration forms), complete supplied types, and attribute names/arguments. List-only normalization preserves their interior lines and gaps; independently supported children apply their own contracts. Attribute arguments do not acquire ordinary argument-list formatting.

### Attribute targets, commas, and grouping

Preserve whether the target shares `[`'s line or starts on an authored later line. Width never detaches a target. Start each attribute below the target when present; target-interior breaks do not transfer ownership of identifier / colon formatting. The closer always uses B, not the target or entry level.

Preserve existing trailing commas without adding/removing punctuation. A separately placed trailing comma uses the entry level before the separate closer. Remove structural gaps after `[`, around a separated target, between target and first entry, and before `]`. Preserve the exact number and placement of blank lines between attribute entries, including gaps on either side of a separated intervening comma. Gaps after the last entry, including around a trailing comma, are closing structural gaps rather than grouping.

## Omitted-Only Lists

Preserve arity and punctuation, including comma-free `<>`, `<,>`, and higher arities.

1. Before multiline classification or width processing, collapse a multiline interior only if its **entire** contents consist of omitted entries, commas, whitespace, and EOLs. Join separated interior token boundaries with no space under [shared joining](foundation.md#whitespace-only-boundary-joining); already-inline spacing remains unchanged.
2. Any comment, directive, disabled text, or other protective trivia anywhere in the interior prevents the whole collapse. Never partially collapse it. A protected single-line list remains compact unless shared comment placement requires a break.
3. In a protected multiline list, place every comma on its own line at B +1 and `>` on its own line at B. Omitted entries create no content or blank lines. Remove structural gaps while preserving protective trivia.
4. Opener-trailing comments stay with `<`; standalone comments before a comma use B +1. Comments after the final comma, or before `>` in a comma-free list, use B. Trailing comments retain their preceding token.

Compact omitted-only lists never expand for width. Interior protection does not protect the separate generic identifier / `<` boundary; that boundary follows its own guard.

## Width And Required Normalization

Required multiline normalization precedes optional width fallbacks. After actual parent/child changes, reconcile required placement, joins, and baselines before the next width decision. Parent-requested and independently discovered formatting use the same profile and structural context. Attribute-induced multiline parameter/type-parameter entries require containing-list chopping under [attribute width order](sequences.md#attribute-width-order).

For parameter/argument lists, independent width includes current shared prefixes and suffixes even through parents without broader formatting. Chop a nonempty list even if exterior text remains overlong afterward; preserve exterior text and emit no further ineffective list diagnostic once its normalization is exhausted.

Declaration type-parameter width splitting is the **final** eligible host fallback: finish earlier host placement/width steps under [declarations](declarations.md), including parameter chopping and applicable name/whole-return-type movement, before expanding a still-overlong inline list. Independent discovery has the same precondition; it does not simulate missing parent work. Required authored-multiline normalization is not delayed until that fallback.

### Supplied-type width order

1. Settle available parent placement, generic-name joining, omitted-list collapse, and already-triggered child shapes. Reconcile actual changes before width-only expansion.
2. Complete available earlier enclosing-owner width steps under [declarations](declarations.md) and [base lists](sequences.md#base-lists). Missing broader enclosing formatting does not gate independent list normalization or width chopping; use the resulting current layout.
3. In direct/member/conditional generic invocations, explicit generic creation, and generic primary-base calls, request eligible value-argument chopping **before** width-only supplied-type chopping in the expression/type child. Empty or omitted value lists supply no step; never introduce an omitted list. Remeasure: a sufficient argument split leaves supplied types compact.
4. Chop an overlong ordinary outer type-argument list before width-only expansion of nested lists in its entries. Place entries, reconcile baselines, then reconsider nested lists in their actual context. An already-multiline inner list instead requires outer multiline normalization before width decisions.
5. Follow shared stopping/exhausted-width rules. Preserve earlier breaks; composed results settle in one fix without ineffective repeated diagnostics.

Call scheduling alone introduces no invocation movement, chain expansion, expression / `(` join, creation `new` / type or type / `(` split/join, or initializer transformation. Primary-base attachment retains its independently specified [type / opener join](leading-parts.md#primary-base-attachment). Type-name/dot splits are not supplied-list width fallbacks.

## Coverage Obligations

Apply the [global test contract](test-contract.md), including its boundary matrix; all conditional categories apply. Require independent/parent-requested agreement and one-fix composition.

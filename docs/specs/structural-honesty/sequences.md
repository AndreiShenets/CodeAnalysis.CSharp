# Sequences

Apply [foundation](foundation.md), [attachment and delimiters](attachment-and-delimiters.md), and the all-host default. This contract owns attribute exteriors, base-list interiors, and constraint-clause interiors. The [constraint-section contract](constraint-sections.md) remains authoritative for the outer group of clauses.

## Attribute Sequences

Apply to every valid attributed declaration/member (including accessors and enum members), local function, parameter, type parameter, parenthesized lambda, and compilation-unit assembly/module attribute sequence. Include parameters of otherwise unformatted hosts, indexer parameters, and extension type parameters/receivers. Compiling-source validity, not the existence of a syntax property or parser acceptance, determines eligibility.

Only lists belonging to one attributed host form a sequence. Nested children and adjacent declarations have independent sequences.

| Boundary | Owner and placement |
| --- | --- |
| First list's `[` start | Containing parent places the attributed host's start |
| Between that host's lists; final list / first non-attribute token | Attributed host applies this exterior contract, even without broader host formatting |
| Each list interior | [Delimited attribute profile](delimited-lists.md#attribute-targets-commas-and-grouping) |
| Other host components and exterior trivia | Their respective owners |

Let **H** be the attributed host's structural start level. Separately placed lists and the first non-attribute token use H; each list's internal B is H. A containing parameter/type-parameter list supplies H for its entry. An inline host without broader parent formatting retains its parent-established start, not an invented parent move or horizontal alignment.

Split the **entire** exterior sequence when any condition holds:

- The span from its first `[` through the first following non-attribute token crosses physical lines. Internal target/attribute/comment breaks and the final-list / following-token boundary count.
- The host is multiline from its first non-attribute token through its last token, excluding exterior leading/trailing trivia. Header, body, initializer, delegated-child, comment, literal, and terminator breaks within that span count, including breaks introduced by actual child normalization in the same fix.
- Relevant current full-line width requires the applicable exterior step below.

In split form, put each subsequent list and the first following non-attribute token on separate code lines at H. Keep the first list's parent-established start. Once triggered, split the whole sequence even if a smaller split would satisfy width. Preserve list order/partitioning, authored exterior blank-line grouping, and code-line separation; never merge or subdivide lists. Exterior standalone comments accompany the following list/code at H under shared comment ownership. No exterior boundary opts into joining.

A fitting entirely inline sequence on a single-line host remains accepted. Exterior splitting does not expand fitting single-line list interiors. Attribute-only multiline content does not make the non-attribute host/header/body multiline or independently move a compact body. Correct owned indentation, comments, and configured EOLs independently of width.

### Compilation-unit variant

Measure/classify the sequence through the first following member token, or through the final `]` when there is no member. Following members are not assembly/module contents: member-interior breaks and preceding using/extern breaks do not trigger the host-multiline condition. EOF is not attributed code; preserve EOF trivia without imposing a final-newline requirement.

[Root container placement](bodies-and-containers.md) establishes the first list's level-0 start before width decisions. Import/member separation preserves the accepted inline final-list / first-member boundary; this exterior contract owns that boundary, not member interiors or other directive/member placement.

### Attribute width order

1. Apply available containing-parent placement/joins and owned trivia correction. Normalize already-multiline attribute interiors, then reconcile required exterior splitting and baselines.
2. Apply width-triggered **whole-sequence exterior splitting before ordinary host header/body width fallbacks**. Remeasure; a sufficient split leaves otherwise accepted host/header/body and list interiors unchanged by width.
3. Apply still-required eligible host width steps. After actual host/child changes, reconcile exterior splitting, baselines, and supported containing parameter/type-parameter list shapes before another width decision. A newly multiline entry requires that list's canonical chopping before width-only attribute-interior expansion.
4. Expand still-single-line attribute interiors only when their current relevant lines remain overlong and expansion is an applicable reduction. Use [delimited-list shape](delimited-lists.md#expanded-shape-and-deliberate-variants), processing eligible lists right to left with remeasurement/stopping; preserve target placement and attribute interiors.
5. Reconcile resulting owner placement and H/B in the same fix. Apply shared exhausted-width behavior, without additional child-interior splits.

Exterior measurement uses current full lines intersecting first `[` through the first following non-attribute token, or final `]` without following code. Internal measurement uses each list's delimiter span under [delimited lists](delimited-lists.md#triggers-and-measurement). Apply shared width/declaration bounds; unrelated lines and absent parent placement do not create compensating attribute transformations. Independent and parent-requested formatting follow the same order.

## Base Lists

Apply identical interior rules to valid class, struct, interface, record-class, record-struct, and enum base lists. An enum has exactly one integral-type entry. The colon is a leading part; this sequence has no closing delimiter or final-entry closing-comment rule.

| Boundary | Owner |
| --- | --- |
| Preceding header / colon start | Declaration |
| Colon / first direct base entry | Base list, including eligible joining |
| Each entry start; entry / comma / next entry | Base list; complete entry interiors remain delegated |
| Type / arguments inside a primary-base entry | [Primary-base attachment](leading-parts.md#primary-base-attachment) and [argument profile](delimited-lists.md#scope-and-profiles) |
| After final entry, including constraints/body/terminator/trailing trivia | Exterior owner |

Let **D** be the enclosing declaration's structural baseline. Every separately placed colon, entry start, and standalone comma uses **D +1**. An inline first entry inherits the colon's structural start level; an inline colon inherits the preceding header component's start level. Successive breaks and preceding child closers add no levels.

Preserve authored leading/trailing colon placement. Declaration-owned newly introduced separation uses a leading colon by default. A colon is leading when separated from preceding header code; only a leading colon joins a separated first entry, with **one space** at an eligible [whitespace-only boundary](foundation.md#whitespace-only-boundary-joining). A trailing colon never joins its separated first entry. Apply eligible joining before shape/width and after actual movement. A guarded separated entry still uses D +1. These rules do not authorize the list to move its exterior start; hosts without an outer placement contract retain that boundary.

For class, struct, record-class, and record-struct headers, require base entries below the preceding header when that header or the base list is multiline, a shared comment rule requires separation, or width processing reaches whole-base placement. The preceding header ends at the primary/positional-parameter closer, otherwise type-parameter closer or identifier. Preserve an authored leading colon or trailing colon whose first entry already starts below the header, and retain an already-separated base list. Newly introduced separation uses a leading colon at D +1; with an authored trailing colon, the declaration retains the colon and the list places its first entry below it. Header multiline shape alone does not chop a fitting one/two-entry list or fitting primary-base arguments. Reconcile name-relative constraint placement after actual base/header changes.

Chop the complete direct-entry sequence after eligible joining when:

- There are more than two direct entries.
- Colon through final entry's last token crosses physical lines, including entry/comment breaks or a first entry separated after a trailing colon.
- Remaining relevant width requires the eligible entry-chopping step below.

Keep the first entry beside the colon where joining/placement permits; retain a protected or trailing-colon-separated first entry. Start every later entry on its own line when chopped. One/two fitting entries can remain together on one colon-led line below the header. A multiline preceding header alone affects outer placement, not internal chopping. Counts exclude nested syntax and do not trigger argument/parameter/type-list expansion.

Preserve authored comma separation; standalone commas and their guarding comments use D +1, and a chopped list's following entry starts separately. No entry/comma boundary joins. Remove structural gaps at colon/first-entry and inter-entry/separator boundaries. Shared trailing comments remain with colon/entry/comma; standalone comments precede the following separated entry/comma at D +1. Comments before the colon and trivia after the final entry remain exterior-owned.

### Base width order

1. Apply available required parent placement, eligible joins, and count/multiline normalization. Normalize children through their owners and reconcile actual changes before width.
2. Complete earlier eligible declaration steps under [declarations](declarations.md): in the class-family mapping these include body/constraint processing and whole-base-list separation.
3. Chop the entire base-entry sequence if relevant lines remain overlong; remeasure and stop optional breaks when they fit.
4. Request any next eligible primary-base argument step through [primary-base attachment](leading-parts.md#primary-base-attachment), before class-family primary-parameter and later name/type-parameter fallbacks. Supplied-type width expansion follows available eligible declaration/base steps, with primary-base value arguments before their supplied type arguments under [delimited lists](delimited-lists.md#supplied-type-width-order).
5. Reconcile parent placement, joins, and baselines after every actual change; preserve previous breaks and stable unavoidable overlength.

Measure current full lines intersecting colon through the final entry's last token using shared width/declaration bounds. Unrelated overlength after parent movement does not chop the entries. Independent/parent-requested normalization agree; composed output settles in one fix.

## Constraint-Clause Interiors

Apply in every valid host: body-bearing/semicolon-only methods, local functions, classes, structs, interfaces, record classes/structs, delegates, and extension blocks. The [constraint section](constraint-sections.md) owns `where` starts, clause ordering, and outer placement; keep its processing/width order authoritative.

| Clause-owned boundary | Required treatment |
| --- | --- |
| `where` / constrained name | Preserve inline or authored separated placement; no joining |
| Name / `:` | Canonical multiline colon placement below name |
| `:` / first constraint | Eligible leading-colon joining below; guarded separation preserved |
| Constraint start; constraint / comma / following constraint | Clause-owned placement/trivia; complete constraint interiors delegated |
| After last constraint | Parent-owned; no closing-delimiter/comment rule |

Let **B** be the section-established structural level of `where`, resolved after section placement. A fitting inline clause inherits the preceding direct header component's start level. Every line-leading internal part uses **B +1**: separated name, colon, constraint, or comma. Repeated breaks never accumulate indentation or inherit a previous sibling's internal continuation.

After eligible joining, a clause is multiline exactly when `where` through the last constraint token crosses physical lines. Opaque constraint/comment breaks count through that span. Every multiline clause takes canonical shape, even with one constraint. Fitting single-line clauses remain inline, including in an expanded section; constraint count and exterior multiline content are not triggers. Correct owned trivia/indentation independently of width.

In canonical multiline shape:

- Keep the parent-established `where` start. Leave the name beside it unless authored separation or shared comment placement requires otherwise; a separated name uses B +1.
- Put `:` below the name at B +1. The first constraint follows it where joining permits; a guarded separated first constraint still uses B +1.
- Put each later constraint on its own line at B +1. Preserve authored comma separation; standalone commas and guards use B +1, followed by a separately started constraint.
- Remove structural gaps at every clause-owned boundary, retaining separated code lines except at the selected colon join. Delegate name and complete constraint interiors, including type syntax, `new()`, nullable/keyword constraints, and `allows ref struct`.

A colon is eligible to join the first constraint with **one space** only when it is on a different physical line from the constrained name's last token. Sharing the name's line makes the join ineligible. Apply this before classification/width and again after canonical colon movement newly enables it. No `where` / name, name / colon, or entry / comma boundary joins. Guarding trivia adds no level; standalone comments before internal parts use B +1 under shared comment ownership.

For width expansion, use the whole canonical shape at the clause's eligible step in [constraint-section processing](constraint-sections.md#processing-and-width), after whole-section placement and earlier eligible host steps. Measure current full lines intersecting `where` through the last constraint token under shared width/declaration bounds. Overlength moved to unrelated lines does not expand a clause. Reconcile section placement, joins, and sibling baselines after actual changes before further width; independent and parent-requested results agree and compose in one fix. No arbitrary split inside a constraint is authorized.

## Coverage Obligations

Apply the [global test contract](test-contract.md), including its boundary matrix; all conditional categories apply. Require list/host-only ownership cases, composed one-fix results, and second-pass stability.

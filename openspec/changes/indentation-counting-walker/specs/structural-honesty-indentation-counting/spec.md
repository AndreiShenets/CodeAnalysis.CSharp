## ADDED Requirements

### Requirement: Structural-honesty counts expected indentation as logical depth
The structural-honesty formatter SHALL compute expected indentation for a target `SyntaxNode` as a logical indentation depth counted from the syntax root to that node, independent of the rendered width or whether the final output uses tabs or spaces.

#### Scenario: Root-level target has zero indentation depth
- **WHEN** the target `SyntaxNode` belongs to a root-level declaration or statement slot with no structurally-owned indented parent slot above it
- **THEN** the walker SHALL return indentation depth `0`

#### Scenario: Rendering settings do not change logical depth
- **WHEN** the same target `SyntaxNode` is evaluated under different supported `indent_style` or `indent_size` settings
- **THEN** the walker SHALL return the same logical indentation depth

#### Scenario: Walker returns indentation count only
- **WHEN** the walker computes indentation for any queried `SyntaxNode`
- **THEN** it SHALL return only the absolute logical `indentsCount`, leaving conversion to spaces or tabs to later formatting logic outside the walker

#### Scenario: Node depth is based on the first syntax token
- **WHEN** a queried `SyntaxNode` spans multiple canonical lines
- **THEN** the walker SHALL return the indentation depth of the canonical line containing that node's first syntax token

#### Scenario: Internal deeper lines do not change the node result
- **WHEN** a queried `SyntaxNode` contains nested child slots that are deeper than its first syntax token line
- **THEN** the walker SHALL not return the deeper child indentation for that node itself

#### Scenario: Root is derived from the queried node
- **WHEN** the walker resolves indentation for a queried `SyntaxNode`
- **THEN** it SHALL derive the active syntax root from that node rather than requiring the caller to pass the root explicitly

#### Scenario: Compilation unit establishes the zero baseline
- **WHEN** the queried node is the `CompilationUnitSyntax`
- **THEN** the walker SHALL return indentation depth `0`

### Requirement: Indentation counting follows canonical structural-honesty newline ownership
The indentation-counting walker SHALL increase indentation only for parent-child steps whose canonical structural-honesty layout places the child on its own indented line relative to the parent anchor.

#### Scenario: Same-line containment does not increase indentation
- **WHEN** the canonical layout keeps the child node on the same physical line as its structural parent anchor
- **THEN** the walker SHALL not add an indentation level for that parent-child step

#### Scenario: Indented continuation line increases indentation
- **WHEN** the canonical layout moves the child node to its own continuation line under the structural parent anchor
- **THEN** the walker SHALL add exactly one indentation level for that parent-child step

#### Scenario: Unrelated whitespace normalization does not increase indentation
- **WHEN** formatting differences are limited to rendered spaces, tabs, or line-ending normalization without changing the canonical parent-child line structure
- **THEN** the walker SHALL not change the logical indentation depth

#### Scenario: Every qualifying structural transition contributes exactly one level
- **WHEN** a canonical parent-child transition moves the child to its own owned line
- **THEN** the walker SHALL increase indentation by exactly `+1` for that transition and never by more than one level for a single transition

#### Scenario: Mixed-family qualifying transitions accumulate
- **WHEN** the canonical path from root to target crosses multiple qualifying newline-owning transitions from different supported families
- **THEN** the walker SHALL sum all such `+1` transitions to compute the final `indentsCount`

#### Scenario: Unsupported target still inherits supported depth
- **WHEN** the queried target node itself is unsupported but its ancestor path contains supported indentation-owning transitions
- **THEN** the walker SHALL return the accumulated inherited depth from supported ancestors without adding unsupported target-owned indentation

### Requirement: Indentation counting handles block families by entry slots
The indentation-counting walker SHALL treat supported `(...)`, `[...]`, and `{...}` regions as structural blocks whose entries and closing delimiters use the canonical block indentation slots defined by structural honesty.

#### Scenario: First multiline block entry increases indentation
- **WHEN** a supported block becomes multiline and the target node is the first entry inside that block
- **THEN** the walker SHALL count one additional indentation level from the block anchor to that entry slot

#### Scenario: Later multiline block entry uses the same indentation depth
- **WHEN** a supported block is multiline and the target node is a later sibling entry in the same block
- **THEN** the walker SHALL return the same indentation depth as the first entry slot in that block

#### Scenario: Closing delimiter does not increase beyond the block anchor
- **WHEN** the target node is the closing delimiter line owner of a multiline supported block
- **THEN** the walker SHALL use the block anchor depth rather than the internal entry depth

#### Scenario: Empty compact block does not create a new indentation slot
- **WHEN** a supported block remains compact because no structural-honesty trigger requires multiline expansion
- **THEN** the walker SHALL not add a block-entry indentation level

#### Scenario: Opening delimiter on a promoted line increases only if the delimiter line itself is separate
- **WHEN** an attached block opening delimiter is canonically promoted onto its own line relative to the parent anchor
- **THEN** the walker SHALL add `+1` for that promoted delimiter line, while still treating internal block entries as a separate deeper slot only when they occupy their own lines

### Requirement: Indentation counting handles invocation-like forms and attached blocks
The indentation-counting walker SHALL follow invocation-family rules for argument lists, tuple elements, collection expressions, casts, keyword-attached blocks, and other supported invocation-like blocks.

#### Scenario: Multiline invocation argument entry increases indentation
- **WHEN** a supported invocation argument list becomes multiline and the target node is an argument entry
- **THEN** the walker SHALL count one additional indentation level from the invocation anchor to the argument slot

#### Scenario: Named argument name and value do not add extra indentation inside the same slot
- **WHEN** the target node is part of a named argument that already occupies a canonical multiline argument slot
- **THEN** the walker SHALL not add an extra indentation level beyond the argument-entry depth unless the value itself triggers a deeper supported family rule

#### Scenario: Attached keyword stays on the anchor depth
- **WHEN** the target node is a supported leading part such as `await`, `new`, `throw`, `ref`, `in`, `out`, `ref readonly`, or `stackalloc` that remains attached to the expression it leads
- **THEN** the walker SHALL not add an indentation level for the leading part token itself

#### Scenario: Inner block of an attached keyword form increases indentation only for its entries
- **WHEN** a supported attached keyword form contains an inner multiline block such as constructor arguments, tuple elements, collection entries, or a raw-string/value block
- **THEN** the walker SHALL add indentation for the inner block entry slots but not for the attached keyword token alone

#### Scenario: Split identifier-plus-block form keeps the block attached to the identifier depth
- **WHEN** the canonical layout splits an identifier or access expression from its attached `(...)`, `[...]`, `{...}`, or `<...>` block onto the next line
- **THEN** the walker SHALL treat the block as attached to that identifier or access expression rather than as an independent body with an extra detached indentation level

#### Scenario: Single multiline block entry does increase block-entry indentation
- **WHEN** a supported block contains exactly one entry and that entry becomes multiline under structural-honesty rules
- **THEN** the walker SHALL create the normal block-entry indentation slot for that single entry

#### Scenario: Existing multiline invocation never collapses back to compact form
- **WHEN** a supported invocation-like construct is already multiline in the source according to its `FullSpan`
- **THEN** the walker SHALL treat the canonical form as multiline for that construct even if width alone would allow a compact form

### Requirement: Indentation counting handles chains by continuation hops
The indentation-counting walker SHALL count indentation for supported chains using the receiver anchor and per-hop continuation slots.

#### Scenario: Chain receiver occupies the anchored body line
- **WHEN** a supported chain becomes multiline and the target node is the receiver expression on the first chain line
- **THEN** the walker SHALL use the anchored body depth without adding an extra hop indentation level

#### Scenario: Receiver promoted to its own line increases indentation
- **WHEN** the canonical layout places the first receiver of a supported chain on its own line relative to the parent anchor
- **THEN** the walker SHALL add `+1` for that promoted receiver line

#### Scenario: Continued chain hop increases indentation relative to the receiver line
- **WHEN** the target node is a continued `.` , `?.`, `->`, or `!.` hop in a multiline supported chain
- **THEN** the walker SHALL add one indentation level from the receiver line to the hop slot

#### Scenario: Attached element-access block does not create an extra hop indentation by itself
- **WHEN** the target node is inside an attached `[...]` or `?[]` block that belongs to the current chain segment
- **THEN** the walker SHALL keep the chain-segment depth and only add indentation for multiline entries inside that attached block

#### Scenario: Post-invocation hop resumes the chain continuation depth
- **WHEN** a multiline invocation appears within a supported chain and the target node is the next hop after the closing `)`
- **THEN** the walker SHALL return the normal continued-hop indentation depth for that resumed chain slot

### Requirement: Indentation counting handles flat operators without extra operator indentation
The indentation-counting walker SHALL treat supported flat operator continuations as anchored expression lines rather than deeper nested indentation levels.

#### Scenario: Flat operator continuation does not add extra indentation beyond the anchored expression depth
- **WHEN** the target node is on a continuation line led by a supported flat operator such as `+`, `??`, `&&`, `||`, `is`, or `as`
- **THEN** the walker SHALL use the anchored expression depth for that line and SHALL not add an extra operator-specific indentation level

#### Scenario: Operand under a flat operator continuation does not gain a second operator-only level
- **WHEN** the target node is the operand led by a supported flat-operator continuation line
- **THEN** the walker SHALL use the same indentation depth as the operator-led continuation slot unless the operand's own supported family introduces a deeper slot

#### Scenario: Prefix unary operator remains attached to its operand slot
- **WHEN** the target node is a supported prefix unary operator or the directly led operand in a canonical unary continuation
- **THEN** the walker SHALL not add an indentation level between the operator and its operand

### Requirement: Indentation counting handles ternary conditionals with deeper branch slots
The indentation-counting walker SHALL treat the condition line and the `?` / `:` branch lines of supported ternary conditionals as distinct structural slots.

#### Scenario: Condition line uses the anchored expression depth
- **WHEN** the target node belongs to the multiline condition portion of a supported ternary expression before the `?`
- **THEN** the walker SHALL use the anchored expression depth for the condition line

#### Scenario: Question-branch line increases indentation by one
- **WHEN** the target node belongs to the branch led by `?` in a multiline supported ternary expression
- **THEN** the walker SHALL add one indentation level relative to the condition line

#### Scenario: Colon-branch line matches the question-branch indentation depth
- **WHEN** the target node belongs to the branch led by `:` in a multiline supported ternary expression
- **THEN** the walker SHALL use the same indentation depth as the `?` branch slot

### Requirement: Indentation counting handles value-anchor layouts
The indentation-counting walker SHALL follow supported value-anchor rules for declarations, assignments, deconstruction, returns, yields, enum member values, and leading-`=` forms.

#### Scenario: Host side stays on the anchor depth
- **WHEN** the target node is on the left-hand or host side of a supported value-anchor construct such as a declaration, assignment target, `return`, or `yield return`
- **THEN** the walker SHALL use the containing statement or declaration depth without adding a value-body indentation level

#### Scenario: Value moved below the host increases indentation
- **WHEN** the target node belongs to the value expression of a supported value-anchor construct whose canonical layout places the value on the next line
- **THEN** the walker SHALL add one indentation level from the host anchor to the value-body slot

#### Scenario: Leading-equals token does not create an extra depth beyond the value-body slot
- **WHEN** the canonical layout uses a supported leading-`=` value-anchor form and the target node is the `=` token or the value directly led by it
- **THEN** the walker SHALL use the value-body indentation depth and SHALL not add a second level for the `=` token itself

#### Scenario: Existing multiline value-anchor never collapses back to compact form
- **WHEN** a supported value-anchor construct is already multiline in the source according to its `FullSpan`
- **THEN** the walker SHALL keep the canonical form multiline for that construct even if width alone would allow a compact form

#### Scenario: Deconstruction left-hand side stays together without internal indentation increase
- **WHEN** the target node belongs to the left-hand side of a supported deconstruction declaration or assignment
- **THEN** the walker SHALL not add a value-body indentation level within the left-hand side tuple solely because the right-hand side moves below

### Requirement: Indentation counting handles headers and embedded statements
The indentation-counting walker SHALL count indentation for supported statement headers, multiline header blocks, and embedded statements according to the canonical guarded-statement rules.

#### Scenario: Header keyword remains at the containing statement depth
- **WHEN** the target node is the leading keyword of a supported statement header such as `if`, `while`, `for`, `foreach`, `switch`, `lock`, `using`, `fixed`, `checked`, or `unchecked`
- **THEN** the walker SHALL use the containing statement depth without adding header-body indentation

#### Scenario: Multiline header condition block increases indentation for internal entries
- **WHEN** a supported header's internal `(...)` region becomes multiline and the target node is inside that block's entry area
- **THEN** the walker SHALL add one indentation level from the header anchor to the header-block entry slot

#### Scenario: Embedded statement on its own line increases indentation relative to the header
- **WHEN** canonical structural-honesty formatting places an embedded statement on its own line below a supported header
- **THEN** the walker SHALL add one indentation level from the header line to the embedded-statement slot

#### Scenario: Header and embedded statement on the same canonical line do not add indentation
- **WHEN** the supported header and its embedded statement remain on the same canonical line because no structural-honesty split is required for that pair
- **THEN** the walker SHALL not add an embedded-statement indentation level for that relationship

#### Scenario: Same-line later statement in the same scope gains the normal scope entry depth after split
- **WHEN** multiple supported statements initially appear on one physical line and canonical structural-honesty formatting splits them into separate lines in the same containing scope
- **THEN** the walker SHALL use the normal containing-scope entry depth for the later statement and SHALL not invent an extra nesting level

#### Scenario: Global statement wrapper stays at top-level depth
- **WHEN** the queried node is `GlobalStatementSyntax`
- **THEN** the walker SHALL return top-level depth `0`, leaving indentation decisions to its contained statement or expression nodes

### Requirement: Indentation counting handles special guarded continuations
The indentation-counting walker SHALL apply the dedicated continuation-slot rules for supported `catch when`, `case ... when`, and multiline `for` headers.

#### Scenario: Catch-when continuation line increases indentation from the catch header
- **WHEN** the target node belongs to a multiline supported `when` filter attached to a `catch`
- **THEN** the walker SHALL add one indentation level from the `catch` header line to the `when` continuation slot

#### Scenario: Case-when guard body increases indentation under the when continuation
- **WHEN** the target node belongs to the guard expression of a multiline supported `case ... when` label
- **THEN** the walker SHALL add one indentation level from the `case` label line to the guard-body slot

#### Scenario: Multiline for-header sections use per-section block entry depth
- **WHEN** a supported `for` header becomes multiline and the target node belongs to its initializer, condition, or iterator section line
- **THEN** the walker SHALL use the shared multiline header-block entry depth for that section slot

#### Scenario: Else, catch, and finally headers stay on their own anchor line depth
- **WHEN** the queried node is an `ElseClauseSyntax`, `CatchClauseSyntax`, or `FinallyClauseSyntax`
- **THEN** the walker SHALL return the indentation depth of that clause header line, with any contained body introducing deeper child slots separately

#### Scenario: Switch label stays at switch-body depth while labeled statements are deeper
- **WHEN** the target node is a `case`, `default`, or ordinary statement label inside a containing scope
- **THEN** the label line SHALL stay at the containing scope depth and only the labeled statements or bodies below it SHALL add `+1`

### Requirement: Indentation counting handles expression-bodied members, lambdas, and anonymous methods
The indentation-counting walker SHALL follow supported expression-body rules for `=>` hosts, lambda bodies, and anonymous-method bodies.

#### Scenario: Default same-line arrow does not add indentation before the body slot is triggered
- **WHEN** a supported expression-bodied member or lambda keeps `=>` on the declaration line under canonical layout
- **THEN** the walker SHALL not add an indentation level between the declaration header and the `=>` token itself

#### Scenario: Expression body under an arrow increases indentation when moved below
- **WHEN** the body of a supported expression-bodied member or lambda is placed on its own indented line below the header or arrow line
- **THEN** the walker SHALL add one indentation level from the host anchor to the body slot

#### Scenario: Multiline parameter-list arrow continuation increases indentation for the arrow line only once
- **WHEN** a supported expression-bodied member or lambda moves `=>` to its own indented line because the parameter list is multiline
- **THEN** the walker SHALL add one indentation level from the header anchor to the arrow line and SHALL use that same slot as the body anchor unless the body introduces a deeper supported family

#### Scenario: Anonymous-method block entries increase indentation inside the delegate body
- **WHEN** the target node is a statement inside a supported anonymous-method block body
- **THEN** the walker SHALL add one indentation level from the anonymous-method body anchor to the block-entry slot

#### Scenario: Accessor block body entries increase indentation inside the accessor body
- **WHEN** the target node is a statement inside a block-bodied accessor such as `get`, `set`, `init`, `add`, or `remove`
- **THEN** the walker SHALL add one indentation level from the accessor line to the accessor-body entry slot

#### Scenario: Accessor without braces does not create a body-entry slot
- **WHEN** a supported accessor form has no block body and keeps its expression or compact form on the accessor line
- **THEN** the walker SHALL not add an accessor-body indentation level by that accessor alone

### Requirement: Indentation counting handles object creation and initializer families
The indentation-counting walker SHALL follow supported object-creation, anonymous-object, collection, array, and `with` initializer rules.

#### Scenario: Created value body increases indentation below the host anchor
- **WHEN** a supported object-creation or `with` expression value moves below its host anchor line
- **THEN** the walker SHALL add one indentation level from the host anchor to the created-value slot

#### Scenario: Initializer opening line stays at the created-value depth
- **WHEN** the target node is the initializer opening delimiter line of a supported multiline initializer
- **THEN** the walker SHALL use the created-value depth and SHALL not add an extra entry indentation level for the opening delimiter itself

#### Scenario: Initializer entry increases indentation inside the initializer block
- **WHEN** the target node belongs to an entry inside a supported multiline object, collection, array, anonymous-object, or `with` initializer
- **THEN** the walker SHALL add one indentation level from the initializer anchor to the initializer-entry slot

#### Scenario: Initializer entry assignment value adds depth only when its own value-anchor rule triggers
- **WHEN** the target node belongs to the value side of an initializer entry assignment
- **THEN** the walker SHALL use the initializer-entry depth unless the entry value itself triggers a deeper supported value-anchor or child-family slot

#### Scenario: Switch arm entry stays at switch-body depth while promoted arm body is deeper
- **WHEN** the target node is a multiline switch arm line that keeps `=>` on the arm line and promotes the arm body below
- **THEN** the arm line SHALL use the switch-body entry depth and only the promoted arm body SHALL add `+1`

### Requirement: Indentation counting handles declaration-signature and generic-header families
The indentation-counting walker SHALL follow supported declaration-signature rules for parameter lists, primary constructors, base lists, generic fallback blocks, and `where` clauses.

#### Scenario: Multiline parameter entry increases indentation inside the parameter block
- **WHEN** a supported declaration or primary-constructor parameter list becomes multiline and the target node belongs to a parameter entry
- **THEN** the walker SHALL add one indentation level from the declaration header to the parameter-entry slot

#### Scenario: Parameter modifier stays attached to the parameter entry depth
- **WHEN** the target node is a parameter modifier within a supported multiline parameter list
- **THEN** the walker SHALL use the same indentation depth as the parameter entry and SHALL not add an extra modifier-only level

#### Scenario: Base-list continuation line increases indentation from the declaration header
- **WHEN** a supported base or interface list moves `:` to its own continuation line
- **THEN** the walker SHALL add one indentation level from the declaration header to the base-list slot

#### Scenario: Additional base types stay at the base-list entry depth
- **WHEN** the target node belongs to a later base type in a multiline supported base list
- **THEN** the walker SHALL use the same indentation depth as the first base-type entry slot

#### Scenario: Each where clause gets its own continuation depth from the declaration header
- **WHEN** a supported declaration formats `where` clauses one per line
- **THEN** the walker SHALL add one indentation level from the declaration header to each `where` clause line

#### Scenario: Wrapped where-clause constraints increase indentation inside the constraint list
- **WHEN** a supported `where` clause moves `:` to the next indented line and formats constraints one per line
- **THEN** the walker SHALL add one additional indentation level from the `where` clause line to the constraint-entry slot

#### Scenario: Generic fallback block creates a multiline type-argument entry depth
- **WHEN** supported generic `<...>` fallback formatting is triggered as the accepted last resort and the target node belongs to a type-argument entry
- **THEN** the walker SHALL add one indentation level from the generic header anchor to the type-argument entry slot

#### Scenario: Declaration-leading modifiers do not create a structural indentation branch
- **WHEN** the target node belongs only to declaration-leading modifiers that are outside structural-honesty ownership
- **THEN** the walker SHALL not add indentation levels for those modifiers by themselves

#### Scenario: Existing multiline signature block never collapses back to compact form
- **WHEN** a supported parameter list, base list, generic fallback block, or `where` clause is already multiline in the source according to its `FullSpan`
- **THEN** the walker SHALL preserve multiline canonical treatment for that construct rather than collapsing it to compact form

#### Scenario: Local functions follow ordinary method-like body and signature rules
- **WHEN** the target node belongs to a `LocalFunctionStatementSyntax` inside a body
- **THEN** the walker SHALL apply the same signature, body-entry, and nested multiline rules used for ordinary methods

### Requirement: Indentation counting handles patterns, switch forms, and query expressions
The indentation-counting walker SHALL follow supported pattern, switch-expression, switch-arm, and query-clause rules.

#### Scenario: Multiline property or list pattern entry increases indentation
- **WHEN** a supported property pattern or list pattern becomes multiline and the target node belongs to one of its entries
- **THEN** the walker SHALL add one indentation level from the pattern anchor to the pattern-entry slot

#### Scenario: Pattern combinator continuation uses the anchored expression depth
- **WHEN** the target node belongs to an `and` or `or` continuation line in a supported multiline pattern expression
- **THEN** the walker SHALL use the anchored continuation depth and SHALL not add an extra combinator-specific indentation level

#### Scenario: Not-pattern operator stays attached to its operand slot
- **WHEN** the target node belongs to a supported `not` pattern or its directly led operand
- **THEN** the walker SHALL not add an indentation level between `not` and its operand

#### Scenario: Multiline switch-expression body increases indentation from the host anchor
- **WHEN** a supported switch expression becomes multiline and the target node belongs to a switch arm entry
- **THEN** the walker SHALL add one indentation level from the switch-expression anchor to the switch-arm slot

#### Scenario: Switch-arm body increases indentation below the arm pattern line when promoted
- **WHEN** a supported switch arm keeps `=>` on the arm pattern line but moves the arm body to the next indented line
- **THEN** the walker SHALL add one indentation level from the arm line to the arm-body slot

#### Scenario: Multiline query uses one clause per line at the query-body depth
- **WHEN** a supported query expression becomes multiline and the target node belongs to a query clause line
- **THEN** the walker SHALL add one indentation level from the query host anchor to the query-clause slot

#### Scenario: Existing multiline pattern or query construct never collapses back to compact form
- **WHEN** a supported pattern, switch-expression, switch arm, or query expression is already multiline in the source according to its `FullSpan`
- **THEN** the walker SHALL keep canonical treatment multiline for that construct

### Requirement: Indentation counting handles declaration and member bodies
The indentation-counting walker SHALL treat declaration bodies that contain members as indentation-owning body scopes when those bodies introduce a real contained-member region.

#### Scenario: Member in a block-scoped declaration body increases indentation
- **WHEN** the target node is the first or later contained member inside a block-scoped namespace, type, or enum body
- **THEN** the walker SHALL add one indentation level from the body owner line to the member-entry slot

#### Scenario: File-scoped namespace does not create a member-entry indentation slot
- **WHEN** the target node is a member contained by a file-scoped namespace
- **THEN** the walker SHALL keep that member at top-level depth rather than adding an extra namespace-body indentation level

#### Scenario: Container nodes return their own first-token depth rather than child-entry depth
- **WHEN** the queried node is a declaration or container node such as a namespace, type, enum, accessor list, property, block, or similar owner with deeper contained members or statements
- **THEN** the walker SHALL return the depth of the canonical line containing that container node's own first syntax token rather than the indentation depth of its contained children

### Requirement: Indentation counting respects explicit exclusions and scope boundaries
The indentation-counting walker SHALL only assign structural indentation for syntax families that are in scope for the current structural-honesty MVP surface.

#### Scenario: Excluded construct does not create a structural indentation decision
- **WHEN** the target node belongs only to an explicitly excluded syntax family such as using directives, namespace declaration qualified names, or malformed recovery syntax
- **THEN** the walker SHALL not add indentation levels that depend on structural-honesty ownership for that excluded family

#### Scenario: Supported suffix structure remains countable even when an excluded prefix exists
- **WHEN** an excluded declaration prefix or non-owned modifier sequence is followed by a supported attached suffix structure such as a parameter list, base list, `where` clause, or expression body
- **THEN** the walker SHALL ignore the excluded prefix for indentation branching and SHALL still count the supported suffix structure normally

### Requirement: Sticky multiline detection uses FullSpan and does not create trivia-owned slots
The indentation-counting walker SHALL use `SyntaxNode.FullSpan` to preserve existing multiline state for supported constructs, while still keeping indentation ownership node-centric and token-slot-based.

#### Scenario: FullSpan crossing lines preserves multiline canonical treatment
- **WHEN** a supported construct's `FullSpan` crosses physical lines in the source
- **THEN** the walker SHALL treat that construct as canonically multiline and SHALL not collapse it back to compact form

#### Scenario: Leading or trailing attached trivia can preserve multiline treatment
- **WHEN** leading or trailing attached trivia inside a construct's `FullSpan` causes that `FullSpan` to cross lines
- **THEN** the walker SHALL preserve multiline canonical treatment for that construct

#### Scenario: Trivia does not create its own indentation slot
- **WHEN** comments, directives, or other trivia preserve multiline treatment for a construct
- **THEN** the walker SHALL not add an independent indentation level for that trivia alone

### Requirement: Walker caching is ancestor-based and root-safe
The indentation-counting walker SHALL cache absolute indentation counts per visited ancestor node and SHALL transparently rebuild that cache when the queried node belongs to a different syntax root.

#### Scenario: Every visited ancestor caches its absolute indentation count
- **WHEN** the walker resolves indentation for a target node
- **THEN** it SHALL cache the absolute `indentsCount` for every visited ancestor on the resolved path, including nodes that contribute no additional indentation

#### Scenario: Nearest cached ancestor short-circuits later queries
- **WHEN** a later query reaches an ancestor node whose absolute `indentsCount` is already cached
- **THEN** the walker SHALL resume computation from that cached ancestor rather than recomputing the whole path from the root

#### Scenario: Cache clears and rebuilds when root changes
- **WHEN** a queried node belongs to a different syntax root than the root currently associated with the cache
- **THEN** the walker SHALL drop the current cache, switch to the new root derived from the queried node, and continue resolution without failing

#### Scenario: Cache keys use exact syntax node instances
- **WHEN** the walker stores or retrieves cached indentation data
- **THEN** it SHALL key cache entries by the exact `SyntaxNode` instances from the active root rather than by structural equivalence, span, or syntax kind

### Requirement: Indentation counting preserves comment and directive slot ownership
The indentation-counting walker SHALL assign comments and directives to the indentation depth of the canonical slot they attach to.

#### Scenario: Comment before the first entry uses the first-entry indentation depth
- **WHEN** a preserved comment attaches to the first entry of a supported multiline block
- **THEN** the walker SHALL use the same indentation depth as that first-entry slot

#### Scenario: Inter-entry comment uses the following entry indentation depth
- **WHEN** a preserved comment between multiline entries attaches to the following entry under canonical placement rules
- **THEN** the walker SHALL use the indentation depth of the following entry slot

#### Scenario: Trailing comment moved to the closing delimiter uses the closing-line depth
- **WHEN** a trailing comment after the last multiline block entry is canonically moved to the closing delimiter line
- **THEN** the walker SHALL use the closing-line indentation depth rather than the internal entry depth

#### Scenario: Directive uses the indentation depth of the slot it belongs to
- **WHEN** a preserved directive stays attached to a supported continuation or entry slot during normalization
- **THEN** the walker SHALL use the indentation depth of that owning canonical slot

### Requirement: Indentation counting is deterministic and bounded by supported syntax
The indentation-counting walker SHALL produce stable results for the same supported syntax tree and SHALL avoid inventing structural indentation for unsupported forms.

#### Scenario: Repeated evaluation returns the same depth
- **WHEN** the walker evaluates the same supported target node repeatedly without structural changes to the syntax tree
- **THEN** it SHALL return the same logical indentation depth each time

#### Scenario: Canonically normalized tree ignores legacy trivia shape
- **WHEN** a supported construct is already in canonical structural-honesty form but the original source used different rendered trivia before normalization
- **THEN** the walker SHALL compute indentation from the canonical structural shape rather than from legacy trivia width

#### Scenario: Unsupported syntax on the path does not introduce guessed indentation
- **WHEN** the path from the root to the target node passes through syntax whose structural-honesty layout rules are not explicitly supported
- **THEN** the walker SHALL not add indentation levels that depend on unsupported layout assumptions

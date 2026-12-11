# Structural Honesty

The language of opinionated C# formatting that uses visual grouping and alignment to make code structure easier to read.

## Language

### Layout decisions

**Current layout**:
The arrangement of code and trivia being evaluated, including existing line breaks and attachment. It may contain formatting violations.

**Target layout**:
The arrangement selected by an agreed formatting operation applied to the current layout. It describes that operation's intended result, not a unique layout for the entire program.

**Accepted layout**:
A placement of code that satisfies the formatting rules. Author choices include permitted line breaks, leading-part placement, and blank lines between entries where the agreed formatting rules preserve grouping; these choices do not permit arbitrary indentation or structural gaps.
_Avoid_: Unique canonical layout

**Canonical shape**:
The structural arrangement required when a layout block is multiline. Its indentation and line-placement rules are deterministic while explicitly accepted choices, such as leading-part placement and preserved entry grouping, remain variable.
_Avoid_: Canonical layout, canonical style (when referring to the whole line or to the decision to expand)

**Expansion**:
A layout transformation that changes a single-line layout block into a multiline one. Expansion does not necessarily chop its entries.

**Chopping**:
A layout transformation that places each entry of a list, or a body, on its own line. Chopping can expand a single-line layout or normalize an already multiline one; moving an intact list onto a continuation line is not chopping.

**Joining**:
A layout transformation that removes a whitespace-only break between two parts and puts them on one line with a specified separator: none or one space. Protective trivia prevents joining.
_Avoid_: Collapse, unwrap

**Inline spacing**:
A layout transformation that sets a whitespace-only gap between two code tokens on the same line to its specified separator: none or one space. It never adds or removes line breaks, and protective trivia prevents it.
_Avoid_: Token spacing, space normalization

**Structural gap**:
A blank or whitespace-only line at a boundary where the formatting rules do not preserve grouping, such as between a header and its body or before a sibling clause. It is not an authored break.
_Avoid_: Structural blank line, blank-line gap

**Trigger**:
A condition that requires a layout block to take its canonical shape: exceeding the line length, containing a multiline part, meeting a family-specific expansion condition such as the chain expansion threshold, or violating indentation, line-ending, or comment-placement rules.

**Syntax width**:
The width of a construct's own text, from its first to its last token, including internal whitespace and comments but excluding indentation and surrounding text.
_Avoid_: Local length, local construct length

**Compact expansion threshold**:
A construct-specific syntax-width limit, entry-count limit, or combination of them, above which a single-line layout requires expansion. It is distinct from line length.

**Authored break**:
A separation of code components onto different physical source lines, introduced by the author as a layout choice. It is distinct from a structural gap or an incorrect continuation indentation.
_Avoid_: Author-selected line break

**Separated part**:
A part that starts its own line instead of continuing the line of the part before it. An attached block whose opener starts its own line is separated, yet still attached.
_Avoid_: Detached part, detached opener

**Short line**:
A source line whose length does not exceed the configured maximum line length.

**Overlong line**:
A source line whose length exceeds the configured maximum line length.
_Avoid_: Over-width line, overlength line

**Line length**:
The length of the entire source line from its beginning, including leading whitespace and all text preceding the construct being considered.

**Width reduction**:
A layout transformation triggered by exceeding the maximum line length or a syntax-width limit, such as moving a header part to a continuation line or chopping a list.
_Avoid_: Width fallback, width movement, width split

**Narrow left part**:
A host's first part whose syntax width is no more than one indentation level, so moving the part after it to a continuation line gains no width. The following part therefore stays on the same line.

**Structural baseline**:
The reference indentation level for a construct's placement, established by its structural or attachment relationship. It is expressed as a whole number of indentation levels, not measured from authored whitespace or the horizontal position where an inline part happens to begin.
_Avoid_: Indentation baseline, indentation start (ambiguous with the beginning of visible code)

**Line-leading code**:
A construct whose first token is the first code token on its physical source line, ignoring preceding whitespace and comments. This describes position, not whether the construct introduces another indentation level.
_Avoid_: Leading part, leading/non-leading (for position; these describe a separate structural role)

**Stable indentation**:
Indentation based on structural relationships rather than the width of preceding text. Changing a declaration from `var` to an explicit type does not shift the layout block of its assigned expression.

**Supported construct**:
A syntax construct the formatter evaluates and can rewrite. An unsupported construct's own layout remains untouched; independently supported children follow their own formatting rules.

**Invisible wrapper**:
A structural container whose visible syntax belongs entirely to its contained construct, with no independent visible component or layout boundary.

### Blocks and their parts

**Layout block**:
A region of code perceived as a visual unit, with vertically identifiable beginning and ending boundaries. An invocation can form a layout block even though it is not a C# statement block.
_Avoid_: Block of code (when the distinction from a C# statement block matters)

**Multiline block**:
A layout block whose beginning and ending are on different source lines. Line breaks within the block count regardless of whether they occur in code, comments, or literal contents.

**Attached block**:
A delimited region `(...)`, `[...]`, `{...}`, or `<...>` that belongs to the identifier or expression immediately before it and moves with it, even when split across lines. An argument list is attached to its invoked name; an object initializer is attached to its creation.

**Block entry**:
One item of an attached block's contents, such as an argument, parameter, type parameter, initializer element, type argument, or switch arm. In canonical shape each entry occupies its own continuation line.
_Avoid_: Item, element (ambiguous with element access)

**Continuation line**:
A source line of a multiline layout block after its first line that carries part of the block's contents. Continuations at the same structural level align; additional indentation represents nesting or an explicitly specified section, not the number of preceding line breaks.

**Flat continuation**:
The single continuation level, one level past the host's structural baseline, shared by all separated parts of one host. Successive authored breaks add no further levels.
_Avoid_: Accumulated indentation

**Closing delimiter**:
The token that ends a multiline attached block. It starts its own line at the structural baseline of the block's beginning, so both boundaries of the block can be read vertically.

**Host**:
The construct a child part belongs to, which decides where that child's layout block begins: a declaration or assignment, an expression-bodied member header, a control-flow statement or clause such as `if` or `catch`, or a lambda. A syntax kind's valid hosts are all the constructs it can appear in.
_Avoid_: Anchor, host anchor, value anchor

**Owner**:
The construct whose formatting rules decide a given boundary. Every boundary has one owner; boundaries inside a child, its child interior, belong to the child.

**Leading part**:
A prefix that visually belongs to the beginning of the following layout block rather than forming a separate host for it. `await`, `return`, and `yield return` are leading parts despite their different roles in C# syntax; combined prefixes such as `return await` belong to the same block beginning. `=` and `=>` are leading parts when they introduce a value or body that continues on the next line; a base-list `:` is also a leading part.
_Avoid_: Leading/non-leading (for line position; use leading-part placement or line-leading code)

**Leading-part placement**:
The position of a leading part such as `=` or `=>` at the end of the host line or beginning of the continuation line. This is an author choice where the agreed formatting rules accept both positions; a required position is part of that construct's canonical shape.
_Avoid_: Trailing arrow, leading arrow (when speaking about the rule rather than one concrete placement)

**Protective trivia**:
Non-whitespace trivia, such as a comment, directive, or disabled text, on a boundary; it keeps the parts it separates on different lines. A boundary carrying it is guarded.
_Avoid_: Guarding trivia, protected trivia

**Protected content**:
Literal contents, documentation comments, directives, and disabled text, which formatting keeps verbatim. Raw-string indentation and the line indentation of a documentation comment are layout, not content.

**Raw-string indentation**:
The whitespace before a multiline raw string's closing `"""`, which the compiler removes from every content line. It is not part of the string's value.

**Comment ownership**:
The association between a comment and the token or block entry it accompanies during formatting. Same-line trailing comments belong to their preceding token or entry, including opening delimiters; standalone comments between entries belong to the following entry.

### Declarations and bodies

**Declaration header**:
The part of a member declaration from its first non-attribute component (a modifier, return type, or constructor name) through the last token before its body or bodyless terminator, such as the parameter-list closer, last `where` constraint, or constructor initializer. Attribute lists are not part of the header, whether inline or on preceding lines, so the header beginning need not be line-leading code.
_Avoid_: Signature (when the body boundary matters), method head

**Header part**:
One whole component of a declaration header, such as its modifiers and keywords, type, or name, which moves as a unit when the header wraps. The first header part never moves.

**Base list**:
A colon-led layout block containing a declaration's base-type entries, or an enum's underlying type. It has no closing delimiter.

**Constraint section**:
The group of type-parameter constraint clauses in a declaration header, treated as one layout unit. Each constraint clause is one entry in the section.
_Avoid_: Parameter list (when referring to `where` clauses)

**Constraint clause**:
One `where T : ...` layout unit within a constraint section, containing the individual constraints on one type parameter. A clause and an individual constraint are different levels of grouping.

**Member body**:
The block body `{ ... }` or expression body `=> expression;` attached to a declaration header. Its beginning is decided by the header's shape, not by the body's contents alone.
_Avoid_: Method body (when the rule applies to any method-like member)

**Compact empty body**:
A comment-free braced body with no statements or members, written on a single line as `{ }` or `{}`. Its compactness describes the body's interior, independently of whether it shares a line with its header.

### Assignments

**Assignment target**:
The operand that receives the value of an assignment, such as `value` in `value += 1` or the tuple in `(a, b) = (b, a)`.
_Avoid_: Left side, receiver (a chain's starting expression)

**Chained assignment**:
An assignment whose assigned value is itself an assignment, as in `first = second = 0`. Each assignment in it contributes one assignment target; the innermost assignment holds the final value.
_Avoid_: Assignment chain (a chain is an access sequence), nested assignment

### Binary expressions and patterns

**Binary unit**:
A topmost binary expression together with every binary expression of the same precedence level reachable through its direct left and right operands; `&&` and `||` share one level. It is chopped as a whole. A parenthesized operand starts a separate unit. Binary patterns form units the same way: `and` and `or` share one unit, and a parenthesized or `not` pattern is a single operand.
_Avoid_: Operator chain (a chain is an access sequence), flattened expression

**Operand**:
An expression or pattern on either side of a binary operator that is not itself part of the unit. A unit has one more operand than it has operators.

**Unary operand**:
The single part an operator applies to outside a binary unit: the operand of a prefix or postfix operator, cast, `ref` or range side, the pattern after `not`, a relational operator, `var` or slice `..`, or the designation after a declaration type.
_Avoid_: Operand (reserved for binary units)

### Keyword expressions

**Keyword-operand parentheses**:
The parentheses that follow an expression keyword and hold its contents, as in `unsafe (*p)`, `checked(x + 1)`, `typeof(int)`, or `__refvalue(r, int)`. Distinct from control-flow parentheses, which follow a statement keyword.
_Avoid_: Call-like keyword, keyword invocation (no method is called)

### Conditional expressions

**Nested conditional**:
A conditional expression that is the when-true or when-false branch of another conditional, directly or wrapped in parentheses, as `isB ? 2 : 0` in `isA ? 1 : isB ? 2 : 0` or `isA ? 1 : (isB ? 2 : 0)`. Both it and the containing conditional chop, giving a staircase of nested levels.
_Avoid_: Conditional chain, conditional unit (a chain is an access sequence; a unit chops as a whole)

### Queries

**Query clause**:
One keyword-introduced step of a query expression: `from`, `let`, `join`, `where`, `orderby`, `select`, `group`, or an `into` continuation. In canonical shape every query clause starts a line at the same structural baseline as the first `from`.
_Avoid_: Query operator, LINQ step

**Clause part**:
A keyword-led portion of a query clause that may move to its own line, such as `in items`, `on customer.Id`, `equals order.CustomerId`, `into customerOrders`, or `by customer.City`. A clause's first part never moves.

### Chains

**Chain**:
A layout block consisting of a receiver followed by successive accesses and their attached invocations or element accesses. A chain inside an argument is a separate chain, although multiline nested content also makes the containing chain multiline.

**Chain hop**:
An access step within a chain, independent of whether it shares a line with the receiver or occupies a continuation line. `.`, `?.`, `!.`, and `->` are equivalent hop forms for layout purposes, despite their different C# semantics.
_Avoid_: Dot count

**Chain segment**:
The receiver, or one chain hop together with the attached `(...)` and `[...]` blocks that follow it before the next hop. `.FilterBy(value)[first]` is one segment; `[...]` and `?[...]` never start a segment of their own.
_Avoid_: Link, step

**Name segment**:
A chain segment without attached blocks, such as `.Console` or `.Libraries`.

**Operation segment**:
A chain segment with at least one attached block, such as `.Where(IsActive)` or `items[index]`.

**Call segment**:
An operation segment that starts with an argument list, such as `.Where(IsActive)` or `nameof(value)`.

**Segment complexity**:
The count of attached blocks, a leading `?.` or `!.`, and attached blocks that contain a chain with at least two call segments in one chain segment, counted only as far as needed to tell whether it exceeds one: `.FilterBy(value)[first]`, `?.Next[second]` and `.FilterBy(other.FilterBy(value).OrderBy(value))` exceed it; `.Console`, `->Next`, `.FilterBy(other.OrderBy(value))`, `.FilterBy(other[key])` and `.FilterBy(nameof(value))` do not.

**Complex segment**:
A chain segment whose own text is longer than fifty characters, whose complexity exceeds one, or that is multiline.
_Avoid_: Heavy segment

**Static path**:
The leading namespace and type names of a chain, `Namespace.ClassName[.OtherClassName]`, such as `System.Console` in `System.Console.WriteLine(value)`. A variable, parameter, field, or property never belongs to one.
_Avoid_: Type chain

**Call chain**:
A chain with at least two hops after its static path, such as `items.FilterBy(value).OrderBy(value)`; `System.Console.WriteLine(value)` and `GetItems().Where(IsActive)` are not call chains.

**Chain head**:
The part of a chain that stays on its first line when the chain expands: the receiver, or the static path standing in for it, together with the first hop's segment while neither is complex (and, for a two-call chain starting with a static path, while their combined syntax width does not exceed fifty characters), such as `state.Libraries` or `System.Linq.Enumerable.Range(first, second)`.
_Avoid_: Initial call

**Chain expansion threshold**:
The hop count after the static path above which an otherwise single-line chain takes a multiline layout; a chain of exactly two such hops expands with a complex segment, or when both hops are calls and the chain exceeds fifty characters (for a static-path head, when the head exceeds fifty characters or the chain exceeds seventy). It is distinct from the maximum line length.

### Statements

**Statement label**:
The `name:` that starts a labeled statement and is the target of `goto name`. Distinct from switch labels (`case`, `default`).
_Avoid_: Label (ambiguous with switch labels)

**Control-flow header**:
The contents of the parentheses that follow a control-flow keyword, such as the condition of `if (a && b)`, the sections of a `for`, or the declaration of a `catch`.
_Avoid_: Condition (when the header is not a single condition)

**Control-flow body**:
The embedded statement governed by a control-flow statement or clause such as `if`, `else`, or a loop. It is always chopped onto its own line; braces are never added or removed.
_Avoid_: Embedded statement, statement body

**Sibling clause**:
A continuation clause of a statement, such as `else`, `catch`, or `finally`, placed relative to the statement's baseline rather than nested inside the preceding body.
_Avoid_: Continuation clause, trailing clause

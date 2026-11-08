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
A list layout transformation that places each entry on its own line. Chopping can expand a single-line list or normalize an already multiline list; moving an intact list onto a continuation line is not chopping.

**Trigger**:
A condition that requires a layout block to take its canonical shape: exceeding the line length, containing a multiline part, meeting a family-specific expansion condition such as the chain expansion threshold, or violating indentation, line-ending, or comment-placement rules.

**Compact expansion threshold**:
A construct-specific length threshold that combines with an entry-count condition to require expansion of a single-line layout. It is distinct from the maximum source-line length; exceeding either the local length or entry count alone need not trigger expansion.

**Author-selected line break**:
A separation of code components onto different physical source lines, introduced by the author as a layout choice. It is distinct from a structural blank line or an incorrect continuation indentation.

**Short line**:
A source line whose length does not exceed the configured maximum line length.

**Line length**:
The length of the entire source line from its beginning, including leading whitespace and all text preceding the construct being considered.

**Indentation baseline**:
The reference indentation level for a construct's placement, established by its structural or attachment relationship. It is expressed as a whole number of indentation levels, not measured from authored whitespace or the horizontal position where an inline part happens to begin.
_Avoid_: Indentation start (ambiguous with the beginning of visible code)

**Line-leading code**:
A construct whose first token is the first code token on its physical source line, ignoring preceding whitespace and comments. This describes position, not whether the construct introduces another indentation level.
_Avoid_: Leading part (a separate structural role)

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

**Closing delimiter**:
The token that ends a multiline attached block. It starts its own line at the indentation baseline of the block's beginning, so both boundaries of the block can be read vertically.

**Host**:
The construct that owns where a layout block begins: a declaration or assignment, an expression-bodied member header, a statement header such as `if` or `catch`, or a lambda.
_Avoid_: Anchor, host anchor, value anchor

**Leading part**:
A prefix that visually belongs to the beginning of the following layout block rather than forming a separate host for it. `await`, `return`, and `yield return` are leading parts despite their different roles in C# syntax; combined prefixes such as `return await` belong to the same block beginning. `=` and `=>` are leading parts when they introduce a value or body that continues on the next line; a base-list `:` is also a leading part.

**Leading-part placement**:
The position of a leading part such as `=` or `=>` at the end of the host line or beginning of the continuation line. This is an author choice where the agreed formatting rules accept both positions; a required position is part of that construct's canonical shape.
_Avoid_: Trailing arrow, leading arrow (when speaking about the rule rather than one concrete placement)

**Comment ownership**:
The association between a comment and the token or block entry it accompanies during formatting. Same-line trailing comments belong to their preceding token or entry, including opening delimiters; standalone comments between entries belong to the following entry.

### Declarations and bodies

**Declaration header**:
The part of a member declaration from its first non-attribute component (a modifier, return type, or constructor name) through the last token before its body or bodyless terminator, such as the parameter-list closer, last `where` constraint, or constructor initializer. Attribute lists are not part of the header, whether inline or on preceding lines, so the header beginning need not be line-leading code.
_Avoid_: Signature (when the body boundary matters), method head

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

### Chains

**Chain**:
A layout block consisting of a receiver followed by successive accesses and their attached invocations or element accesses. A chain inside an argument is a separate chain, although multiline nested content also makes the containing chain multiline.

**Chain hop**:
An access step within a chain, independent of whether it shares a line with the receiver or occupies a continuation line. `.`, `?.`, `!.`, and `->` are equivalent hop forms for layout purposes, despite their different C# semantics.
_Avoid_: Dot count

**Initial call**:
The first invocation in a chain, which can form its single-line beginning even when later hops occupy separate lines.

**Chain expansion threshold**:
A line-length threshold used together with the number of chain hops to determine whether an otherwise single-line chain needs a multiline layout. It is distinct from the overall maximum line length.

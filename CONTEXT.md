# Structural Honesty

The language of opinionated C# formatting that uses visual grouping and alignment to make code structure easier to read.

## Language

**Accepted layout**:
A placement of code that satisfies the formatting rules. The same code can have multiple accepted layouts: a short assigned expression may remain inline or start on a correctly indented next line chosen by the author.
_Avoid_: Unique canonical layout

**Short line**:
A source line whose length is less than the configured maximum line length.

**Line length**:
The length of the entire source line from its beginning, including leading whitespace and all text preceding the construct being considered.

**Author-selected line break**:
A line break introduced by the author as a layout choice. A break before an assigned expression can remain even when the expression would fit inline, provided the resulting layout satisfies the formatting rules.

**Layout block**:
A region of code perceived as a visual unit, with vertically identifiable beginning and ending boundaries. An invocation can form a layout block even though it is not a C# statement block.
_Avoid_: Block of code (when the distinction from a C# statement block matters)

**Multiline block**:
A layout block whose beginning and ending are on different source lines. Line breaks within the block count regardless of whether they occur in code, comments, or literal contents.

**Comment ownership**:
The association between a comment and the layout element it accompanies during formatting. A same-line trailing comment belongs to the preceding block entry, including the last entry; a standalone comment between entries belongs to the following entry.

**Stable indentation**:
Indentation based on structural relationships rather than the width of preceding text. Changing a declaration from `var` to an explicit type does not shift the layout block of its assigned expression.

**Leading part**:
A prefix that visually belongs to the beginning of the following layout block rather than forming a separate host for it. `await`, `return`, and `yield return` are leading parts despite their different roles in C# syntax; combined prefixes such as `return await` belong to the same block beginning.

**Chain**:
A layout block consisting of a receiver followed by successive accesses and their attached invocations or element accesses. A chain inside an argument is a separate chain, although multiline nested content also makes the containing chain multiline.

**Chain hop**:
An access step within a chain, independent of whether it shares a line with the receiver or occupies a continuation line. `.`, `?.`, and `!.` are equivalent hop forms for layout purposes, despite their different C# semantics.
_Avoid_: Dot count

**Initial call**:
The first invocation in a chain, which can form its single-line beginning even when later hops occupy separate lines.

**Chain expansion threshold**:
A line-length threshold used together with the number of chain hops to determine whether an otherwise single-line chain needs a multiline layout. It is distinct from the overall maximum line length.

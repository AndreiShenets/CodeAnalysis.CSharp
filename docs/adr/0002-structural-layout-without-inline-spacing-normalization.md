---
status: accepted
partially-superseded-by: 0003-explicit-boundary-joining-before-layout.md
---

# Structural layout without inline-spacing normalization

Structural honesty corrects structural indentation and introduces required line breaks; it is not a general horizontal-whitespace formatter. Preserve authored code-line boundaries even when the code would fit inline, and preserve whitespace between parts that remain on the same line, including before comments and punctuation. This keeps author-selected layout intact and avoids mixing structural readability with token-spacing preferences.

This narrows the canonical shape in [ADR 0001](0001-accepted-layouts-with-canonical-shapes.md): it specifies indentation and required line placement, not counts of inline spaces. It supersedes requirements to join explicit-interface names, isolated arrows and expressions, detached semicolons or commas, or multiline empty parameter lists. Removing structural blank lines remains allowed, but must leave a line break between previously separated code parts. Configured owned line endings and removal of trailing whitespace on lines the formatter breaks remain in scope.

Preservation does not prevent adding a required break, such as moving an arrow below an expanded constraint section. Comment relocation must preserve code order and existing code-line separation; it is not permission to collapse code onto one line. Each syntax kind still owns only its direct boundaries, so preserving a delegated interior does not establish that interior's final indentation.

Before:

```csharp
class C
{
    public   static
void
M  () {}
}
```

After:

```csharp
class C
{
    public   static
        void
        M  ()
    {}
}
```

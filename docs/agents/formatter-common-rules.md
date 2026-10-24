# Common formatting rules

Agreed cross-kind defaults and patterns live here, with applicability, structural-role mappings, and exceptions stated directly. Exact outputs and edge cases belong in reviewed tests. Explicit kind-specific exceptions must be agreed and tested. Terminology belongs in `GLOSSARY.md`, maintained through `domain-modeling`.

## Defaults

1. **Structural indentation:** derive indentation from structural relationships, not authored whitespace columns.
2. **Preservation:** preserve inline spacing and existing breaks except explicitly selected transformations.
3. **Protected content:** respect protected trivia and child interiors. Use shared operations for permitted ordinary-comment adjustments; preserving comments does not prohibit their agreed indentation correction. Reconcile protection cases for literal contents, disabled text, documentation, and directives with reviewed tests; existing shared trivia cases are in `tests/CodeAnalysis.CSharp.Tests/Extensions/SyntaxTriviaExtensionsTests.cs` and `tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests/SharedTriviaRegressionTests.cs`.
4. **Host applicability:** apply supported formatting across valid hosts unless explicitly excluded. An exclusion's exact scope matters; exclusion of one parent boundary does not automatically exclude every descendant, or vice versa.
5. **Width:** use width only to trigger agreed transformations. Preserve unavoidable overlong lines when no permitted transformation helps; width does not authorize arbitrary splitting.

If a default and an existing expectation disagree, surface the concrete case for review. Do not silently choose whichever is easiest to implement.

## Shared patterns

### Normalize, reconcile, then reduce width

Apply required placement, eligible whitespace-only joins, and child normalization before width-only transformations. Reconcile changed placement and structural baselines before measuring again. Apply eligible width reductions from right to left, remeasuring after each step and stopping when the relevant lines fit. This defines formatting behavior, not a universal traversal schedule or permission to inspect child interiors.

Only explicitly eligible boundaries may join. A join replaces whitespace and line endings with the boundary's agreed separator; existing inline spacing stays unchanged. Comments, directives, disabled text, and other non-whitespace trivia protect separation. Remove permitted structural gaps without crossing these barriers or reordering code/comments.

### Structural baselines and comment ownership

An attached block shares its preceding component's structural baseline. Multiline entries use one additional level; the closing delimiter aligns with the block's baseline. Header continuations, entry nesting, and separately indented sections have distinct roles; successive line breaks do not accumulate levels.

Same-line trailing comments stay with their preceding token or entry, including an opening delimiter. Standalone comments between entries accompany the following entry. Closing-boundary comment indentation depends on the pattern: parameter/argument-list closing comments align with the closer, while standalone comments inside a braced body use entry indentation. Preserve authored grouping where the pattern permits it; remove only structural gaps.

## Pattern families and variants

### Delimited lists

Chopping places every entry on a separate line one level inside the opener's structural baseline, with the closer on its own line at that baseline. Entry interiors remain independently formatted. Opener attachment and following exterior placement belong to the host.

- **Parameter and argument lists:** nonempty multiline lists take this shape; exceeding the applicable width also triggers chopping. Entry count alone does not. Empty lists preserve their authored single-line or multiline shape, including comment-containing lists; width alone does not expand them. Remove structural gaps without collapsing an authored multiline empty list.
- **Type-parameter lists:** share the chopped shape, but width chopping is the declaration's final fallback after earlier eligible reductions.
- **Attribute lists:** entries use opener baseline +1 when the target is absent or inline. An author-separated target uses baseline +1 and its entries +2; the closer still uses the opener baseline. Preserve target placement and authored inter-entry grouping; parameter, argument, and type-parameter lists remove those gaps. Entry count alone does not trigger attribute-list expansion.

An already multiline list can need chopping without further expansion. Here the method/header boundaries are already placed; the list operation only normalizes its entries and closer.

Before:

```csharp
class C
{
    void M(int first,
        int second, int third)
    { }
}
```

After:

```csharp
class C
{
    void M(
        int first,
        int second,
        int third
    )
    { }
}
```

### Whole sequences with independently compact entries

Placing a whole sequence one entry per line does not require expanding the interiors of fitting entries. Sequence placement and entry-internal layout have separate triggers and owners.

- **Constraint sections:** place the whole section below the header, one clause per line, when the preceding header is multiline, there are more than two clauses, any clause start is separated, any clause is multiline, or the eligible width step requires it. Count clauses, not individual constraints. Clause starts align one level beyond the declaration-name component's baseline. One or two fitting clauses may remain inline; moving the section can leave clause interiors compact. The final clause's following exterior boundary remains host-owned.
- **Attribute sequences:** use whole-sequence placement with independently formatted attribute lists and no count trigger. Their triggers, resulting placement, and width priority are stated under Attribute exterior placement below.

### Colon-led lists and clauses

These layout blocks have no closing delimiter. Their following exterior boundary does not become an owned closing boundary.

- **Constraint clauses:** multiline shape requires a leading colon, with the first constraint beside it and later constraints on separate continuation lines. Join a colon on a later line than the constrained name to the first constraint with one space when unprotected. A colon still sharing the name's line does not join a separated first constraint. A protected first constraint uses the same level as the colon and later constraints. The number of individual constraints does not itself trigger chopping; the section's greater-than-two-clause rule is separate.
- **Base lists:** count direct base entries; more than two requires chopping. Both leading and trailing colon positions are accepted. Join a leading colon to the first base entry with one space when unprotected; a trailing colon does not join a separated entry. Multiline detection spans the colon through the final entry, including a trailing-colon/first-entry break. A fitting one- or two-entry list can remain intact on one leading-colon continuation line; a multiline preceding header alone does not chop the entries.

### Leading parts, attachment, and guarded operands

A leading part and its operand can share one continuation line. At an eligible whitespace-only boundary, join them with the selected separator; behind protective trivia, retain separation and apply the operand's structural baseline.

- **Constructor initializers:** join a leading colon to `base`/`this` with one space, and the keyword to its argument opener with no space. Preserve a trailing colon with a separately placed keyword. Newly introduced initializer separation uses a leading colon. Separated colon, keyword, and protected opener all use declaration baseline +1; breaks between them add no extra level.
- **Primary-constructor base types:** join the base type to its argument opener with no space. A protected detached opener uses the base-entry start level +1, unlike the flat ordinary-constructor-initializer pattern. Argument-list interiors follow the list pattern.
- **Method and constructor arrows:** both arrow placements are ordinarily accepted. Newly introduced expression separation defaults to a trailing arrow; an expanded method constraint section or separated constructor initializer requires a leading arrow. Join a leading arrow to its expression with one space when unprotected. A protected expression below a leading arrow uses one additional level; after a trailing arrow it uses declaration baseline +1.

The same comment barrier therefore preserves different operand offsets:

Before:

```csharp
class C
{
    C()
        : /* initializer */
base()
    { }

    int M()
        => /* expression */
1;
}
```

After:

```csharp
class C
{
    C()
        : /* initializer */
        base()
    { }

    int M()
        => /* expression */
            1;
}
```

### Flat declaration headers

Ordinary header continuations use one level beyond the declaration's first-token baseline, regardless of preceding header breaks. Constraint sections use the declaration-name component's baseline; member bodies retain the first-token baseline. These roles remain distinct when names or other components move.

Join a method or constructor name to its parameter opener with no space at an unprotected separated boundary; for generic methods, the type-parameter child precedes the opener. The same rule joins a class, struct, or record name (or its type-parameter child) to a primary-parameter opener. Preserve authored separation between a declaration name and its type-parameter opener. Other parameter-list hosts do not inherit opener joining merely from sharing list interiors.

Apply width fallbacks only to components present in that declaration: methods have a return-type step, constructors an initializer step, and classes base-list/primary-base steps. Structs and record declarations map the same structural roles to their own prefix tokens and legal base entries, omitting inapplicable steps rather than inventing equivalent ones. Child support alone does not authorize additional host transformations.

### Braced bodies

Separate host placement of a body's start from the body's entry and closing-brace layout. Direct statements start on separate lines one level inside; the closer uses the brace baseline. Type bodies apply the entry pattern to members, with their actual owner handling the braces and member boundaries.

Compact comment-free empty bodies move intact and retain their interior shape. Already multiline empty bodies remain multiline. Remove gaps at the beginning/end of a body while preserving authored blank-line grouping between entries. Directive boundaries partition trivia; brace-edge cleanup does not reach through a directive to erase internal grouping.

A fitting single-line comment-only body may remain compact. If relevant width remains excessive after required placement and indentation, move its closing brace to its own line even when the comment line remains unavoidably overlong. Opening-brace-attached comments stay attached; do not split their text to meet width.

### Standalone punctuation

Preserve authored punctuation separation; width does not introduce arbitrary punctuation breaks. Use the owning structural baseline: declaration start for method/constructor semicolons, entry level for list commas, and explicit-interface-specifier start +1 for detached dots and their following tokens. A standalone comment guarding punctuation stays before it on its own line at the punctuation's indentation.

### Attribute exterior placement

Consider the attribute lists belonging to one host as one sequence. Split the whole sequence when its first opener through the first following non-attribute token spans lines, the host's non-attribute content is multiline, or relevant width requires exterior splitting. Start every subsequent list and the following non-attribute token on separate lines at the host baseline. Preserve the first list's established start, list order/partitioning, and authored exterior blank-line grouping. Once triggered, split the whole sequence even if one break would satisfy width.

Normalize required multiline layout first. For width-only changes, split the exterior sequence before ordinary host header/body fallbacks, then expand still-overlong list interiors only after those host steps, remeasuring between reductions. Fitting list interiors can remain compact after exterior splitting.

Host multiline detection excludes attributes and exterior trivia; attribute-only changes do not themselves make the remaining header/body multiline. For assembly/module attributes, following members are not the attributed host's contents: their interior breaks do not trigger splitting. Without following code, end the sequence at the final closer and preserve EOF trivia. Exterior placement can apply across hosts without enabling other unsupported host transformations. Attribute entry interiors remain child-owned.

### Partial separation without compulsory chopping

Ref types and explicit-interface specifiers preserve accepted partial separation. Their width or multiline children do not introduce list-style internal breaks, and their boundaries do not join authored code lines. Normalize owned indentation, structural gaps, EOLs, and comment placement while preserving child interiors; actual shape changes can still affect independently supported host operations.

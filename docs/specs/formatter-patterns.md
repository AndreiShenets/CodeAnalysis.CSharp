# Legacy Formatter Pattern Map

This inventory retains unmigrated spec relationships under [source authority](structural-honesty/index.md#sources-and-status). Durable patterns belong in [common guidance](../agents/formatter-common-rules.md) and reviewed tests, reached through the [formatter workflow](../../.agents/skills/formatter-workflow/SKILL.md#2-settle-expected-behavior). Retire these entries as their requirements acquire durable homes.

## Shared mechanics

| Pattern | Authoritative home | Mapping check |
| --- | --- | --- |
| Direct-boundary ownership | [Foundation](../specs/structural-honesty/foundation.md#rewrite-ownership-and-contextual-observation) | Identify the owner of each start, separator, and interior. Moving a child start and normalizing its interior are separate responsibilities. |
| Normalize, reconcile, then reduce width | [Processing model](../specs/structural-honesty/foundation.md#processing-model) and [rewrite order](../specs/structural-honesty/foundation.md#rewrite-order) | Map required placement, child normalization, changed baselines, eligible width steps, and stopping. A shared order does not make every token boundary eligible. |
| Structural indentation | [Indentation](../specs/structural-honesty/foundation.md#indentation-and-whitespace) | Distinguish declaration baseline, flat continuation, entry nesting, and an explicitly defined section baseline. Horizontal token columns are not structural levels. |
| Selected whitespace-only joins | [Joining](../specs/structural-honesty/foundation.md#whitespace-only-boundary-joining) and [guards](../specs/structural-honesty/attachment-and-delimiters.md#guarded-boundaries) | Match boundary eligibility, replacement separator, leading/trailing placement, and the following part's baseline when protected. |
| Comments, gaps, and preserved grouping | [Trivia](../specs/structural-honesty/foundation.md#indentation-and-whitespace) and [comment ownership](../specs/structural-honesty/attachment-and-delimiters.md#comment-ownership) | Separate structural gaps from authored grouping; identify opener-attached, entry-attached, and closing-token comments. Read the kind-specific closing-comment and directive-partition rules. |
| Boundary coverage | [Test contract](../specs/structural-honesty/test-contract.md#boundary-coverage) | Reuse equivalence classes and preservation checks, then add the mapped pattern's conditional cases and interactions. |

## Kind patterns and deliberate variants

| Pattern | Existing contracts | Preserve these distinctions when mapping |
| --- | --- | --- |
| Delimited-list chopping | [Parameters](../specs/structural-honesty/syntax/parameter-list.md#accepted-layouts-and-triggers), [arguments](../specs/structural-honesty/syntax/argument-list.md#syntax-kind-and-owned-layout), [type parameters](../specs/structural-honesty/syntax/type-parameter-list.md#parent-cooperation-and-width-processing), [attributes](../specs/structural-honesty/syntax/attribute-list.md#canonical-boundaries) | Arguments already inherit parameter interiors. Type-parameter width chopping is a final fallback. Attribute targets can add an entry level, and attributes preserve inter-entry grouping; parameter/type-parameter lists remove those gaps. Empty-list rules are explicit, not inferred from delimiters. |
| Whole-sequence chopping with compact children | [Constraint sections](../specs/structural-honesty/constraint-sections.md#placement), [attribute sequences](../specs/structural-honesty/syntax/attribute-list.md#host-owned-exterior-placement) | The sequence and its entries have separate triggers and owners. The greater-than-two threshold counts constraint clauses only; attribute sequences have no count trigger. Define first-entry separation, final-boundary treatment, and the exact multiline span for each mapping. |
| Clause-internal chopping | [Constraint clauses](../specs/structural-honesty/syntax/type-parameter-constraint-clause.md#canonical-boundaries) | Distinct from section chopping: individual constraints have no count trigger. A multiline clause requires a leading colon. With no closing delimiter, the clause does not acquire ownership of following exterior trivia. |
| Base-entry sequence with a leading part | [Base lists](../specs/structural-honesty/syntax/base-list.md#accepted-layouts-and-triggers), [class placement](../specs/structural-honesty/syntax/class-declaration.md#base-list-placement-and-cooperation) | Count direct base entries, with a greater-than-two trigger. The colon-through-last-entry span includes a trailing-colon/first-entry break. Both colon positions remain accepted. A fitting one/two-entry list can stay intact on one leading-colon continuation line; preceding-header multiline shape alone does not chop its entries. There is no closing delimiter or closing-comment boundary. |
| Primary-base opener attachment | [Primary-constructor base types](../specs/structural-honesty/syntax/primary-constructor-base-type.md#joining-baselines-and-triggers) | Reuse zero-space joining and argument-list interiors. A protected detached opener uses entry-start level plus one; the ordinary constructor initializer's explicitly flat component baseline is a separate variant. |
| Flat declaration header and ordered fallbacks | [Methods](../specs/structural-honesty/syntax/method-declaration.md#header-extent-and-indentation), [constructors](../specs/structural-honesty/syntax/constructor-declaration.md#triggers-and-right-to-left-width-processing), [classes](../specs/structural-honesty/syntax/class-declaration.md#processing-and-right-to-left-width) | Map actual components and eligible breaks. Methods have a return-type step; constructors have an initializer step; classes have base-list/primary-base steps. Ordinary continuations, name-relative constraint sections, and first-token body baselines are distinct roles. |
| Braced-body placement and entry layout | [Method body start](../specs/structural-honesty/syntax/method-declaration.md#block-body-start), [blocks](../specs/structural-honesty/syntax/block.md#accepted-layouts-triggers-and-canonical-shape), [class bodies](../specs/structural-honesty/syntax/class-declaration.md#type-body-and-members) | Separate parent placement from brace/entry ownership. Compact empty bodies move intact. Comment-only bodies have a width rule of their own. The class mapping substitutes members for statements and explicitly assigns ownership; it does not turn a type body into a statement-block node. |
| Leading parts and protected operands | [Arrow clauses](../specs/structural-honesty/syntax/arrow-expression-clause.md#canonical-shape), [constructor initializers](../specs/structural-honesty/syntax/constructor-initializer.md#canonical-shape-and-context), [constraint clauses](../specs/structural-honesty/syntax/type-parameter-constraint-clause.md#canonical-boundaries) | Compare accepted positions, the formatter-introduced default, mandatory leading placement, and guarded-operand offsets. Initializer colons and ordinary arrows permit both positions but have different defaults and offsets; multiline constraint clauses require leading colons. |
| Preserved standalone punctuation | [Method semicolons](../specs/structural-honesty/syntax/method-declaration.md#semicolon), [constructor semicolons](../specs/structural-honesty/syntax/constructor-declaration.md#semicolons-and-bodyless-forms), [list commas](../specs/structural-honesty/syntax/parameter-list.md#comma-line-placement-and-barriers), [explicit-interface dots](../specs/structural-honesty/syntax/explicit-interface-specifier.md#starting-line-baseline) | Preserve separation, but map the baseline: declaration start for semicolons, entry level for commas, specifier starting-line level plus one for detached dots/following tokens. Width does not grant arbitrary punctuation breaks. |
| Attribute exterior placement across hosts | [Attribute hosts](../specs/structural-honesty/syntax/attribute-list.md#host-owned-exterior-placement), [local-function applicability](../specs/structural-honesty/syntax/local-function-statement.md#attribute-placement) | Host-multiline and attribute-multiline spans are distinct. Attribute-only changes do not themselves make the remaining header/body multiline. An authorized exterior boundary does not enable the rest of an unspecified host. |
| Partial separation without compulsory full chopping | [Ref types](../specs/structural-honesty/syntax/ref-type.md#accepted-layouts-and-triggers), [explicit-interface specifiers](../specs/structural-honesty/syntax/explicit-interface-specifier.md#accepted-layouts-and-triggers) | These are not comma-list profiles. Authored partial separation remains accepted; width/multiline children do not introduce their own internal breaks. Actual shape changes still propagate to independently specified host operations. |

## Representative mappings

The [struct](../specs/structural-honesty/syntax/struct-declaration.md), [record-class](../specs/structural-honesty/syntax/record-declaration.md), and [record-struct](../specs/structural-honesty/syntax/record-struct-declaration.md) contracts map the class patterns above to their own boundaries. They specify prefix-token roles, applicable base entries, skipped width stages, and kind-specific coverage; use those mappings rather than inferring host authorization from child support.

### Chopping an already multiline list

The method/header boundaries are already placed. Parameter-list normalization chops the entries; the list was already expanded before this operation.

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

### Shared guards, different operand offsets

Both comments protect separation. Constructor-initializer parts share the header continuation level; a protected expression below a leading arrow uses an additional level. These are specified variants of the same guarded-boundary mechanism.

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

## Shared-contract extraction candidates

- **Delimited lists:** argument lists already reuse parameter rules. A neutral shared home could also serve type parameters and attributes, provided empty behavior, target nesting, grouping, and width eligibility remain explicit profile differences.
- **Braced bodies:** block-owned entry/closing-brace/comment rules can supply a shared body profile when mapping type members. Keep each syntax kind's actual ownership explicit.
- **Declaration terminators:** method and constructor semicolon policies duplicate the same baseline, preservation, and comment rules; applicability belongs in each host contract.
- **Whole sequences:** constraint and attribute sequences share whole-sequence placement with independently compact child interiors. Their trigger spans, count policies, baselines, and exterior grouping differ; extraction must preserve those parameters.

These are retained candidates, not instructions to create another contract system. Capture agreed reusable defaults in [common guidance](../agents/formatter-common-rules.md), exact behavior in reviewed tests, and preserve unmigrated requirements under source authority. Preserve agreed variants rather than silently standardizing their outputs.

## Terminology

Use [expansion and chopping](../../GLOSSARY.md#layout-decisions) independently: expansion changes a single-line layout block to multiline; chopping places each list entry on its own line, including in an already multiline list. Treat an existing spec's phrase "expand a multiline list" as a terminology-review candidate, not permission to change its required output. Distinguish both from moving an intact child below its host.

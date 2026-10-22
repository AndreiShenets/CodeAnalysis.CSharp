# Structural Honesty Coverage And Migration Audit

Audit baseline: [9ad1d81](https://github.com/AndreiShenets/CodeAnalysis.CSharp/commit/9ad1d8145d7201661db4d1df2be1f06511b58556). Contract reorganization: [#244](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/244). This records evidence and remaining work, not a second behavioral contract. Read [shared rules](../../specs/structural-honesty/index.md) and the [executable-case map](../../../tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests/README.md) for current navigation.

Existing GitHub issue bodies are intentionally unchanged in this refactor. Their accepted behavior remains in force; obsolete requests to publish per-kind documents follow the repository's [current publication workflow](../../agents/issue-tracker.md#when-a-skill-says-publish-to-the-issue-tracker). Pinned snapshots retain provenance, while the map below identifies the live rule homes.

## Removed Contract Map

Every former syntax document maps below. Shared rules preserve general requirements and variants; tests provide concrete cases. The historical [syntax directory](https://github.com/AndreiShenets/CodeAnalysis.CSharp/tree/9ad1d8145d7201661db4d1df2be1f06511b58556/docs/specs/structural-honesty/syntax) remains an immutable audit source, not the live contract home.

| Former contracts | Shared home | Executable evidence / pending delivery |
| --- | --- | --- |
| `parameter-list`, `argument-list`, `type-parameter-list` | [Delimited lists](../../specs/structural-honesty/delimited-lists.md) | Corresponding list suites cover interiors, empty/comment forms, host baselines, width order and trivia; selected outer joins remain #45 |
| `attribute-list` | Delimited lists; [sequences](../../specs/structural-honesty/sequences.md) | Attribute suites cover target nesting, grouping, whole-sequence placement and actual child reconciliation; future comma joining remains staged in #45 |
| `base-list`, `type-parameter-constraint-clause` | Sequences; [constraint sections](../../specs/structural-honesty/constraint-sections.md) | Base/clause and host suites distinguish count/span/width triggers, section-before-interior expansion, flat base versus name-relative section baselines |
| `primary-constructor-base-type`, `constructor-initializer` | [Leading parts](../../specs/structural-honesty/leading-parts.md) | Primary-base/initializer/argument suites distinguish protected-opener offsets and width order; ordinary initializer joins remain #45 |
| `arrow-expression-clause`, `ref-type` | Leading parts | Method/constructor expression-body and ref suites cover scoped host behavior, barriers, partial separation, literals and actual parent reconciliation |
| `explicit-interface-specifier` | Leading parts; [cooperation](../../agents/formatter-cooperation.md) | Full dot/following-token behavior remains #51; some method tests preserve the older flat following-identifier baseline |
| `type-argument-list`, `generic-name`, `invocation-expression`, `object-creation-expression` | Delimited lists; leading parts; cooperation | #242 owns ordinary/omitted profiles and actual owner scheduling. Baseline has no dedicated implementation/suite; generic preservation fixtures are not coverage of those profiles |
| `method-declaration`, `constructor-declaration` | [Declarations](../../specs/structural-honesty/declarations.md); leading parts | Header/body/attribute/expression/semicolon suites, plus list/clause composition; gaps #45/#51/#242 and constructor discrepancy below |
| `class-declaration`, `struct-declaration`, `record-declaration`, `record-struct-declaration` | Declarations; [bodies and containers](../../specs/structural-honesty/bodies-and-containers.md) | Existing suites primarily cover constraints/lists/attributes. Full header/base/body/member/terminator delivery remains #230/#236/#237/#238 |
| `local-function-statement` | Sequences; constraint sections | `LocalFunction` attribute/constraint suites preserve narrow host scope; broader behavior is definition work in #132 |
| `compilation-unit`, `block` | Bodies and containers | Root transition/EOF/script and all-host block suites provide substantial executable evidence; unresolved cooperation skips remain decisions, not accepted outputs |

## Required Coverage That Survives The Migration

The [global matrix](../../specs/structural-honesty/test-contract.md) remains mandatory at every owned boundary; all conditional categories applied in the former contracts. This audit located representative cases, not an exhaustive proof of the matrix. Unverified cells must not be reported as either covered or missing without inspection.

- Lists: every valid host and supported descendant through unformatted parents; attached/protected/detached baselines; no count trigger; literal/comment multiline span; standalone punctuation; empty/omitted profiles; owner-only interior preservation versus composition; parent-requested/independent agreement and exhausted exterior width.
- Attributes: all valid host families, assembly/module EOF case, target levels, grouping on both sides of commas, single/multiple lists, non-attribute host span, whole-sequence-before-interior width, parameter/type-parameter reconciliation, and unrelated bracketed-list preservation.
- Bases/constraints: one/two/more-than-two entries at the correct ownership level; enum underlying types; leading/trailing/guarded colons; mixed sibling starts; opaque multiline types; continued names; parent-only diagnostics; section/entry/argument/list width stopping points.
- Declarations: every valid form/host, semicolon-only and optional post-brace forms, attributes/documentation/trailing-comment trigger perimeter, every width stopping point and skipped stage, compact/multiline/comment-only bodies, child-induced changes, and actual baseline reconciliation.
- Type profiles: valid modifier/file-local/partial/nested combinations, both record-class spellings, interface-only struct bases, no struct primary-base-argument stage, positional `property:`/`field:`/`param:` attributes, explicit rather than synthesized members, all member kinds and body grouping. Existing constraint matrices do not establish coverage of these pending boundaries.
- Containers: every direct statement/member/root-entry category; absent root sections and regular/script forms; exact file-edge/EOF/final-newline behavior; directive-partitioned body gaps; comment-only width before/after parent relocation; no root-only width fallback.
- Partial separation: ref host/wrapper baselines and all valid explicit-interface hosts; isolated dot/following-token ownership, no width splits/joins, actual identifier-relative list placement and host reconciliation.
- Composition: distinguish owner-only and supported-composed expectations; use the harness's one-fix settings where required. An older test's name or final output alone does not establish one-application convergence.

## Pending Or Conflicting Baselines

| Work | Evidence and migration boundary |
| --- | --- |
| [#45](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/45) selected joins | Method/constructor opener and ordinary initializer joins are agreed but absent at the audit baseline. Retained-detachment fixtures need migration when those operations are delivered. Leading-arrow, base-colon, constraint-colon and primary-base joins already have active cases. |
| #45 staged attribute-comma change | The issue records future attribute-entry/comma joining; current shared profile and fixtures preserve standalone commas. Keep the staged change explicit until implementation updates the rule and expectations together. Type-parameter-comma joining is not approved by that decision. |
| [#51](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/51) explicit-interface offsets | `MethodDeclaration/Header/Tests.cs` retains following identifiers aligned with continued qualifiers. The agreed starting-line-relative offset remains pending; those fixtures are not counterexamples to the shared profile. |
| [#230](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/230), [#236](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/236), [#237](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/237), [#238](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/238) full type hosts | Existing tests intentionally retain unimplemented prefix, body, base and terminator boundaries. Preserve completed constraint/list behavior while migrating composed expectations; source-synthesized record members are not body entries. |
| [#242](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/242) supplied generics | The implementation branch also records a newer using-interior policy. It is not merged into the audit baseline. Reconcile its policy and tests with the shared exclusion at integration; a link to remote progress is not evidence of local coverage. |
| Local-function coverage | Async and nested attributed-local interactions were not established by this audit. Inspect existing coverage before adding cases; this is not a new behavior decision. |
| Constructor trailing-comment semicolon | Confirmed during this refactor: constructors follow the shared multiline-comment rule, just like methods. `SharedTriviaRegressionTests.No_diagnostic_for_constructor_attached_semicolon_after_multiline_comment` and `Fix_method_semicolon_does_not_change_sibling_constructor_attached_boundary` still preserve attachment. Follow-up must correct the constructor semicolon operation and these expectations, covering bodyless/expression forms, comments/directives, configuration, one-fix composition and stability. This is an agreed implementation gap, not an accepted exception. |

## Skipped Cooperation Decisions

Keep these expectations unresolved until their owning interaction is agreed; do not use them as target output merely because a fixture exists:

- `Block/AllHostsTests.cs`: method/following-field width; adjacent-field width; comma-separated-field/lambda width; if/else width; lambda/method width; nested if-header/comment-block width.
- Delegate full-line exterior-prefix cooperation in `TypeParameterList` and delegate host suites: the existing skips prohibit recovering earlier snapshots to simulate missing parent placement.
- Legacy assignment/invocation fixtures remain historical material, not adopted contracts.

# Formatter Cooperation Boundaries

Read when changing traversal, contextual observation, host/child scheduling, or a formatter's edit scope. [Implementation conventions](formatter-implementation.md#structure) define default direct-child ownership. This document records approved cooperation beyond a context-free kind operation; [shared patterns](../specs/structural-honesty/index.md#shared-rules) own observable layout rules.

Each request acts on actual syntax and returns an actual result. Pass structural context through direct owners, attach changed results, reconcile required parent placement/joins/baselines, then make the next width decision. Authorization to observe a span or request a child operation does not transfer the child's interior edits. Missing parent support grants no compensating child transformation.

## Observation And Edit Inventory

| Operation | Permitted context / observation | Edit boundary |
| --- | --- | --- |
| Declaration header | Its defined first/last-token physical span and actual direct-child shape, including comments/literals within that span | Own tokens and direct starts; there is no conceptual-header Roslyn node that grants descendant ownership |
| Method/constructor body placement | Direct body's multiline shape, statement presence, relevant comments and current width after prior placement | Body/arrow-clause start only; block and expression interiors remain child-owned |
| Parameter, argument, declaration-type-parameter, supplied-type lists | Expected structural opener context and relevant current full lines; parent-requested chopping at its eligible step | Entry/separator/closer boundaries, not exterior opener placement or entry interiors |
| Attribute host | Its own attribute sequence; final list/following-token boundary; first non-attribute through final host token for host shape | Inter-list and following-code boundaries; containing parent owns the first `[`, each list owns its interior |
| Compilation-unit attribute host | First `[` through first following member token, or final `]` with no member | Same exterior sequence boundaries at root level; member interiors, imports and EOF are not part of the host-multiline trigger |
| Attributed parameter/type-parameter entry | Actual attribute exterior/interior changes and containing-list shape | Containing list places entry/first `[`. Attribute host places later lists/following code; lists retain interiors. Reconcile containing-list shape before optional attribute-interior width |
| Constraint-section host | Its direct `ConstraintClauses`, preceding header span, physical clause spans, separated starts and declaration-name baseline | Clause starts only; establish all sibling starts before requesting interiors. Final-clause exterior remains with its owner |
| Constraint clause | Own first/last-token span, supplied baseline, relevant current lines and explicit host requests | Clause-internal boundaries only; independent analysis does not invoke the parent formatter |
| Base list | Supplied declaration baseline, colon placement/separation context, bounded current lines and actual direct-entry results | Entry/comma boundaries; declaration places colon, entries own type/call interiors |
| Primary-base entry | Direct `Type` and `ArgumentList`, actual results and placement context | Type/opener boundary; list/type owners retain interiors |
| Constructor initializer | Constructor-established placement/baseline and colon-through-argument-closer physical shape | Colon/keyword and keyword/opener boundaries; constructor owns initializer start and following body; list owns arguments |
| Arrow clause in methods/constructors | Enclosing declaration header, first-token baseline, trailing comments/current width and initializer placement; expression shape and comments through semicolon boundary | Arrow/expression boundary and expression start only; declaration owns clause start and semicolon |
| Explicit-interface specifier | Starting-source-line structural baseline, direct name/terminal-dot boundary | Dot boundary only; qualifying-name interior remains delegated |
| Explicit-interface host | Its specifier and following direct identifier, `this`, or `operator` boundary | Following-token boundary, including hosts without broader formatting; child never edits this sibling token |
| Ref type | Ordinary host continuation context, including scoped wrappers and actual whole-ref-type movement | Ref/readonly/type starts only; underlying type and host placement stay with their owners |
| Generic name | Direct identifier/list boundary, actual name placement, current width context | Identifier/`<` boundary; list owns entries; enclosing owner owns whole-name placement |
| Braced container | Direct source statements or members and boundary trivia; statement kind does not gate start placement | Own braces/direct entry starts. Type bodies are not `BlockSyntax`; synthesized record members are not source entries |
| Compilation unit | Direct externs/usings/attributes/members and their boundary trivia; regular or script source kind | Root starts only, including `GlobalStatement` wrapper starts. Wrapped statement and namespace interiors remain delegated; EOF is not a closing delimiter |

The arrow exception applies only to methods and constructors. Explicit-interface following-token cooperation applies to methods, properties, indexers, events, operators and conversions. All-host attribute and constraint placement remains narrow even when it runs under otherwise unformatted hosts; local functions do not thereby acquire complete method formatting.

## Direct-Owner Request Paths

- **Declaration lists and sections:** method/constructor/type declaration → direct parameter/type-parameter list or constraint section → clause. Each eligible owner requests child normalization or width processing at the pattern's stage.
- **Type bases:** class/record-class → base list → primary-base entry → arguments/type. Struct/record-struct use the mapped base path without a primary-base argument stage. No declaration reaches through a base entry to edit or preview its argument list.
- **Supplied types:** declaration → return type/base list; base list → entry; entry → type; type wrapper/qualified name → direct type/name children; generic name → supplied list → direct type entries. Otherwise-unformatted intermediate owners may pass context and request supported child operations without gaining new token-boundary formatting.
- **Calls:** invocation schedules its direct value arguments before width completion of its invoked expression; explicit creation schedules direct value arguments before its type; primary-base entry likewise orders arguments before its type. Generic names nested under member/conditional forms are reached through those direct expression/name owners. A type-list formatter never inspects sibling argument lists. Empty/omitted value lists skip that stage.
- **Actual-change reconciliation:** child changes can require parent shape, attributes, sections, body/arrow placement, selected joins and new baselines to settle. Required normalization precedes optional width; available enclosing steps precede supplied-type width, outer supplied lists precede nested width, and declaration type parameters retain their separate final-fallback order.

Call/creation scheduling authorizes no new `new`, callee, type, opener, initializer, chain, or dot placement. Independent analysis and parent-requested processing use the same rules; they do not preview descendants, invoke missing ancestor formatting, or recover earlier snapshots to manufacture exterior width context.

## Width And Indentation Context

Use current layout under the [measurement bounds](../specs/structural-honesty/foundation.md#trigger-model). Full-line measurement is not permission to traverse arbitrary ancestors or observe siblings. Declaration-owned decisions exclude enclosing prefixes and following declarations; supplied-type ordering uses propagated actual owner context, not a widened measurement scope.

Use the shared structural indentation walker/cache for current layout. The owner applying a move supplies target-relative offsets; callers reconcile changed baselines before requesting further children. [Cache transfer and result ownership](formatter-implementation.md#ownership-and-results) remain kind-neutral. A closing delimiter inside a child never becomes an exterior body's baseline.

## Extending Cooperation

For any additional ancestor/sibling/deeper-descendant observation or cross-owner request, present the smallest concrete need and obtain explicit agreement. Record the permitted observation, actual request path, edit owner, and stopping boundary here; record observable behavior in a shared pattern or reviewed test. Existing output tests, visual similarity, and incomplete parent support do not establish architecture permission.

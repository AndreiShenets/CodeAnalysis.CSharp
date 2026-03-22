## Context

The current structural-honesty implementation is a narrow first slice centered on `EqualsValueClauseSyntax`. The analyzer and fixer already share one rewriter path through `StructuralHonesty.Analyze(...)` and `StructuralHonesty.Fix(...)`, and the existing tests establish the core expectations for canonical layout, trivia preservation, idempotence, and `.editorconfig`-driven indentation and line endings. MVP requirements still call for invocation-like forms under the same `ASCA0001` contract, so the next slice needs to extend the shared normalization core without turning the formatter into a general whitespace engine.

Invocation-like forms are the next meaningful cluster because they share one visual problem: once an invocation expands across lines, the formatter needs a consistent answer for opening parentheses, closing parentheses, commas, named arguments, nested invocation indentation, and wrappers such as `await`. These constructs also interact with the existing value-anchor slice, which makes them a good boundary for the next capability-level change.

## Goals / Non-Goals

**Goals:**
- Extend structural-honesty support to argument lists, argument nodes, invocation expressions, and `await` expressions under the existing `ASCA0001` contract.
- Keep analyzer and fixer behavior on one shared normalization path so supported invocation-like nodes cannot drift between detection and fixing.
- Define one canonical multiline layout for invocation-like constructs that is deterministic, idempotent, and covered by analyzer, fixer, trivia-preservation, nested-scenario, and configuration-sensitive tests.
- Preserve current safety boundaries by leaving unsupported or unsafe invocation-adjacent cases unchanged.

**Non-Goals:**
- Adding chain layout support such as member-access continuation rules or conditional access alignment.
- Expanding into declarations, initializers, lambdas, anonymous methods, or broader expression families from later MVP phases.
- Introducing a preserve-input mode, relaxed compatibility mode, custom suppression comments, or custom generated-code markers.
- Taking ownership of general whitespace, brace placement, or other formatting concerns that remain under SDK and `.editorconfig` formatting.

## Decisions

### Decision: Treat invocation-like forms as one capability with multiple syntax-entry points

The change covers `ArgumentListSyntax`, `ArgumentSyntax`, `InvocationExpressionSyntax`, and `AwaitExpressionSyntax` together rather than as unrelated micro-features.

Rationale:
- The canonical layout for these nodes is interdependent; argument formatting is not meaningful without the invocation and parenthesis rules that host it.
- Grouping them in one capability matches the requirement language in `FR-009` better than creating four fragmented proposal-level changes.

Alternatives considered:
- Implement each syntax node as a separate OpenSpec change. Rejected because it would force repeated proposal/design work for one layout family and make review of cross-node canonical rules harder.
- Implement invocations first and defer arguments/await. Rejected because it would create partial behavior where the outer node claims support before inner layout rules are stable.

### Decision: Keep one shared supported-syntax surface and add invocation kinds only when rewrite logic is ready

Supported invocation-like kinds should be added to the shared structural-honesty support surface only when the rewriter can safely analyze and normalize them.

Rationale:
- This preserves the existing contract that analysis and fixing use the same support boundary.
- It avoids the failure mode where a node starts reporting `ASCA0001` before the fixer or deeper rewrite path can honor the same behavior safely.

Alternatives considered:
- Register analyzer support for a broader set of nodes early and rely on no-op fixes. Rejected because it violates the shared-core intent and risks confusing diagnostics.

### Decision: Canonical multiline invocation layout is anchored at the call site, with argument content owned by argument-list and argument visitors

The invocation expression should decide when the overall call becomes multiline and what indentation level the call body uses. `ArgumentListSyntax` should own opening and closing parenthesis placement plus comma-ended lines. `ArgumentSyntax` should own per-argument details such as named arguments and nested multiline expressions. `AwaitExpressionSyntax` should act as a thin wrapper that composes with the invocation rules rather than inventing a separate layout family.

Rationale:
- This keeps responsibilities local and reduces duplicate trivia manipulation.
- It fits the current rewriter shape, where node-specific visitors can share helper methods without introducing a second formatting pipeline.
- It makes `await` support mostly compositional, which lowers risk and keeps canonical output consistent across awaited and non-awaited calls.

Alternatives considered:
- Let `InvocationExpressionSyntax` rewrite the entire subtree itself. Rejected because it would duplicate argument-level logic and make nested cases harder to reason about.
- Let `ArgumentListSyntax` drive all indentation decisions, including call-site context. Rejected because it lacks enough outer context for root vs nested invocation behavior.

### Decision: Reuse the existing safety model and be explicit about deferrals

Invocation-like rewriting should keep the same conservative safety posture already used for equals-value clauses: unsupported or unsafe forms remain unchanged, especially where directives, unsupported chain behavior, or ambiguous continuation ownership would make rewrites risky.

Rationale:
- This aligns with `FR-007`, `EC-001`, and `FR-014`.
- It keeps the slice incremental instead of forcing chain or conditional-access support prematurely.

Alternatives considered:
- Broaden support to chain-adjacent constructs in the same change. Rejected because member-access continuation is its own canonical-layout problem and deserves a separate capability.

### Decision: Follow the existing test contract pattern for each syntax family within the capability

The implementation should add explicit tests for no-diagnostic, diagnostic-and-fix, idempotence, trivia preservation, nested or mixed scenarios, and relevant indentation and line-ending variants for invocation-like forms.

Rationale:
- The current equals-value slice already demonstrates this pattern and it maps directly to `FR-011`, `NFR-001`, `NFR-002`, and `NFR-003`.
- It documents canonical output through tests instead of prose-heavy formatter rules.

Alternatives considered:
- Rely on a smaller happy-path test set first. Rejected because this family has too many trivia and nesting interactions to postpone safety coverage.

## Risks / Trade-offs

- [Invocation and argument visitors may fight over the same trivia] -> Keep ownership boundaries explicit and centralize shared indentation/trivia helpers instead of duplicating token rewrites.
- [Invocation support can accidentally absorb chain-layout decisions] -> Treat member access, conditional access, and member binding as out of scope for this change unless they are already canonical without new rules.
- [Analyzer coverage may become broader than fixer safety] -> Add new supported kinds only with matching safe rewrite behavior and tests.
- [Configuration-sensitive output increases test surface] -> Reuse the existing editorconfig test helpers and limit configuration assertions to cases where output materially changes.

## Migration Plan

No product migration is required. This is an additive expansion of `ASCA0001` behavior inside the existing package. Delivery should stay incremental: implement one invocation-family sub-slice at a time behind the shared rewriter, keep unsupported forms unchanged until their tests and rewrite logic are ready, and update README scope only after the capability is implemented.

## Open Questions

- Should canonical invocation layout permit any safe single-line nested argument forms once the outer invocation is multiline, or should the entire supported subtree normalize toward one stricter multiline shape?
- Are there existing Roslyn edge cases around named arguments with comments or skipped tokens that should be treated as deferred safety boundaries in this slice?

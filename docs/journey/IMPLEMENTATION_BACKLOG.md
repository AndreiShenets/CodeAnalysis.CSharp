---
metadata:
  createdAt: 2026-03-21
  preparedBy: OpenCode using `docs/journey/REQUIREMENTS.md` and `TECHNICAL_SPEC.md`, with github-copilot/gpt-5.4
---
# Structural Honesty Implementation Backlog

## Summary

- This backlog translates `docs/journey/REQUIREMENTS.md` and `TECHNICAL_SPEC.md` into an implementation checklist for a junior-middle developer.
- Work must stay incremental, TDD-first, and centered on one shared `StructuralHonestySyntaxRewriter` reused by both analyzer and code fix provider.
- Do not call the work MVP-complete until all syntax families required by `FR-009` are implemented.

## Source Documents

- `docs/journey/REQUIREMENTS.md`
- `TECHNICAL_SPEC.md`

## Delivery Terms

- `Early preview`: Phases 1-4 complete (`value-anchor` + `invocation-like` + `chains`)
- `Preferred next slice`: `lambdas` + `anonymous methods`
- `Requirements-complete MVP`: all families required by `FR-009`

## Working Rules

- Keep one shared normalization core under `src/CodeAnalysis.CSharp/`.
- Reuse `StructuralHonesty.Analyze(...)` and `StructuralHonesty.Fix(...)` as the only public orchestration entry points.
- Add tests before or together with implementation for each syntax family.
- For each implemented family, add at least: `NoDiagnostic`, `DiagnosticAndFix`, `Idempotence`, `TriviaPreservation`.
- Unsupported or unsafe constructs must remain unchanged.
- Generated files must be skipped by default.
- Do not add new runtime dependencies.

## Backlog

## Phase 1 - Core setup and value-anchor foundation

Phase 1 starts with the shared supported-syntax refactor and immediately continues into the first real formatting slice. Helper work for trivia, indentation, and rewriter flow should be implemented only as needed to support `EqualsValueClauseSyntax`, assignment expressions, and parenthesized expressions, not as a separate backlog item.

### B-001 | Create shared supported-syntax registry
**Why:** analyzer and code fix currently duplicate supported node lists.  
**Files:** `src/CodeAnalysis.CSharp/StructuralHonestySupportedSyntax.cs`, `src/CodeAnalysis.CSharp/StructuralHonestyDiagnosticAnalyzer.cs`, `src/CodeAnalysis.CSharp.CodeFixes/StructuralHonestyFixProvider.cs`  
**Tasks:**
- add a shared registry of supported `SyntaxKind` values
- expose helper methods to check whether a node is supported
- expose helper method to find the nearest supported ancestor for the fixer
- remove duplicated syntax-kind switch/list logic from analyzer and fixer
**Done when:** analyzer and fixer both use the same source of truth.

### B-006 | Implement `EqualsValueClauseSyntax`
**Why:** this is the smallest useful anchor-layout family and a good first vertical slice.  
**Files:** `src/CodeAnalysis.CSharp/StructuralHonestySyntaxRewriter.cs`, `tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests.cs`  
**Tasks:**
- implement `VisitEqualsValueClause`
- normalize canonical multiline `=` anchor layout
- preserve comments around `=` and the value expression
- avoid rewriting unsupported edge cases
- add the full test set immediately for this area: `NoDiagnostic`, `DiagnosticAndFix`, `Idempotence`, `TriviaPreservation`, and one nested scenario
**Done when:** canonical multiline `=` formatting works, is idempotent, and ships with its full test set.

### B-007 | Implement assignment expressions
**Why:** same anchor pattern as `=` clause, but with left/operator/right behavior.  
**Files:** `src/CodeAnalysis.CSharp/StructuralHonestySyntaxRewriter.cs`, `tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests.cs`  
**Tasks:**
- implement `VisitAssignmentExpression`
- support all assignment operator kinds already included in supported syntax
- reuse common left/operator/right helper logic where possible
- add the full test set immediately for this area: `NoDiagnostic`, `DiagnosticAndFix`, `Idempotence`, `TriviaPreservation`, and one nested scenario
**Done when:** assignments and compound assignments follow one canonical multiline layout and ship with their full test set.

### B-008 | Implement parenthesized expressions only where owned by structural honesty
**Why:** later invocation and grouping scenarios depend on stable multiline parenthesis behavior.  
**Files:** `src/CodeAnalysis.CSharp/StructuralHonestySyntaxRewriter.cs`, `tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests.cs`  
**Tasks:**
- implement `VisitParenthesizedExpression`
- keep scope limited to structural-honesty-owned multiline layout scenarios
- do not take over general whitespace/braces formatting responsibilities
- add the full test set immediately for this area: `NoDiagnostic`, `DiagnosticAndFix`, `Idempotence`, `TriviaPreservation`, and one nested scenario
**Done when:** multiline parenthesized expressions normalize safely without scope creep and ship with their full test set.

## Phase 2 - Invocation-like forms

### B-010 | Implement argument list handling
**Why:** invocation formatting depends on stable open/close and comma-separated argument layout.  
**Files:** `src/CodeAnalysis.CSharp/StructuralHonestySyntaxRewriter.cs`, `tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests.cs`  
**Tasks:**
- implement `VisitArgumentList`
- normalize multiline opening/closing parenthesis positions
- ensure commas in multiline argument lists end lines correctly
- preserve comments attached to parentheses, commas, and arguments
- include configuration-driven tests for this area where relevant: `indent_style`, `indent_size`, and line ending behavior
- add the full test set immediately for this area: `NoDiagnostic`, `DiagnosticAndFix`, `Idempotence`, `TriviaPreservation`, and one nested scenario
**Done when:** multiline argument lists become deterministic, comment-safe, and ship with their full test set.

### B-011 | Implement argument node handling
**Why:** named arguments and multiline nested expressions need per-argument control.  
**Files:** `src/CodeAnalysis.CSharp/StructuralHonestySyntaxRewriter.cs`, `tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests.cs`  
**Tasks:**
- implement `VisitArgument`
- support named arguments and nested multiline expressions
- reuse helpers for left/right alignment and indentation
- include configuration-driven tests for this area where relevant: `indent_style`, `indent_size`, and line ending behavior
- add the full test set immediately for this area: `NoDiagnostic`, `DiagnosticAndFix`, `Idempotence`, `TriviaPreservation`, and one nested scenario
**Done when:** individual arguments normalize correctly inside multiline lists and ship with their full test set.

### B-012 | Implement invocation expressions
**Why:** invocation-like forms are a core family in `FR-009`.  
**Files:** `src/CodeAnalysis.CSharp/StructuralHonestySyntaxRewriter.cs`, `tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests.cs`  
**Tasks:**
- implement `VisitInvocationExpression`
- handle root and nested invocation indentation
- coordinate with argument-list formatting without duplicate logic
- include configuration-driven tests for this area where relevant: `indent_style`, `indent_size`, explicit line endings, and inferred line endings
- add the full test set immediately for this area: `NoDiagnostic`, `DiagnosticAndFix`, `Idempotence`, `TriviaPreservation`, and one nested scenario
**Done when:** multiline invocations use one canonical layout and ship with their full test set.

### B-013 | Implement await expressions
**Why:** `await` is a common wrapper over invocation-like forms and should reuse the same patterns.  
**Files:** `src/CodeAnalysis.CSharp/StructuralHonestySyntaxRewriter.cs`, `tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests.cs`  
**Tasks:**
- implement `VisitAwaitExpression`
- align `await` with the invocation foundation
- cover nested await + invocation + assignment scenarios
- include configuration-driven tests for this area where relevant: `indent_style`, `indent_size`, explicit line endings, and inferred line endings
- add the full test set immediately for this area: `NoDiagnostic`, `DiagnosticAndFix`, `Idempotence`, `TriviaPreservation`, and one nested scenario
**Done when:** `await` restructuring is deterministic, aligned with invocations, and ships with its full test set.

## Phase 3 - Chains and continuation layout

### B-015 | Implement member-access chains
**Why:** chains are a major syntax family and interact heavily with invocations.  
**Files:** `src/CodeAnalysis.CSharp/StructuralHonestySyntaxRewriter.cs`, possibly `src/CodeAnalysis.CSharp/StructuralHonestyLayoutHelpers.cs`, `tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests.cs`  
**Tasks:**
- implement `VisitMemberAccessExpression`
- add helper logic for chain analysis and top-chain indentation
- define one canonical dot-placement strategy
- preserve comments around dots and chained calls
- add the full test set immediately for this area: `NoDiagnostic`, `DiagnosticAndFix`, `Idempotence`, `TriviaPreservation`, and one nested scenario
**Done when:** chained member access and chained invocations normalize consistently and ship with their full test set.

### B-016 | Evaluate conditional access and member binding support
**Why:** they are chain-adjacent but should only be added if they can reuse the same rules safely.  
**Files:** `src/CodeAnalysis.CSharp/StructuralHonestySyntaxRewriter.cs`, `src/CodeAnalysis.CSharp/StructuralHonestySupportedSyntax.cs`, `tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests.cs`  
**Tasks:**
- decide whether current chain helpers are sufficient
- if yes, implement `ConditionalAccessExpression` and `MemberBindingExpression`
- if not, leave them as explicit deferred scope in code comments/backlog notes
- if implemented, add the full test set immediately for the supported area: `NoDiagnostic`, `DiagnosticAndFix`, `Idempotence`, `TriviaPreservation`, and one nested scenario
**Done when:** support is either implemented cleanly with its full test set or explicitly deferred without unsafe partial behavior.

## Phase 4 - Preferred next slice after early preview

### B-018 | Implement lambdas
**Why:** this is the recommended next slice after Phase 4 and reuses established left/operator/right patterns.  
**Files:** `src/CodeAnalysis.CSharp/StructuralHonestySyntaxRewriter.cs`, `tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests.cs`  
**Tasks:**
- implement `VisitSimpleLambdaExpression`
- implement `VisitParenthesizedLambdaExpression`
- support expression-body and block-body layout where owned by this formatter
- add the full test set immediately for this area: `NoDiagnostic`, `DiagnosticAndFix`, `Idempotence`, `TriviaPreservation`, and one nested scenario
**Done when:** multiline lambda layout is deterministic, idempotent, and ships with its full test set.

### B-019 | Implement anonymous methods
**Why:** same family cluster as lambdas and similar body-layout concerns.  
**Files:** `src/CodeAnalysis.CSharp/StructuralHonestySyntaxRewriter.cs`, `tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests.cs`  
**Tasks:**
- implement anonymous method restructuring
- align body indentation behavior with lambda decisions where appropriate
- preserve comments before parameter list and body
- add the full test set immediately for this area: `NoDiagnostic`, `DiagnosticAndFix`, `Idempotence`, `TriviaPreservation`, and one nested scenario
**Done when:** anonymous methods share the same structural-honesty principles as lambdas and ship with their full test set.

## Phase 5 - Requirements-complete MVP hardening

### B-021 | Implement conditional and boolean expressions
**Why:** explicitly required by `FR-009`.  
**Tasks:**
- add shared binary-expression helpers if needed
- implement precedence-safe multiline layouts
- add the full test set immediately for this area: `NoDiagnostic`, `DiagnosticAndFix`, `Idempotence`, `TriviaPreservation`, and one nested scenario
**Done when:** supported boolean/conditional layouts are canonical, safe, and ship with their full test set.

### B-022 | Implement declarations and initializers
**Why:** explicitly required by `FR-009`.  
**Tasks:**
- add declaration-oriented formatting support
- implement initializer families incrementally
- keep unsupported declaration shapes as no-op
- add the full test set immediately for each implemented family: `NoDiagnostic`, `DiagnosticAndFix`, `Idempotence`, `TriviaPreservation`, and one nested scenario
**Done when:** declaration and initializer families required for MVP are covered and ship with their full test set.

### B-023 | Implement expression-bodied members and string concatenation
**Why:** explicitly required by `FR-009`.  
**Tasks:**
- add expression-bodied member support using established anchor/continuation rules
- add string-concatenation support carefully, with precedence and trivia tests
- defer broader string/interpolation heuristics only if they are outside current approved scope
- add the full test set immediately for each implemented family: `NoDiagnostic`, `DiagnosticAndFix`, `Idempotence`, `TriviaPreservation`, and one nested scenario
**Done when:** these required families are implemented or clearly separated from future-scope heuristics, and implemented ones ship with their full test set.

### B-024 | Add generated-code, unsupported-syntax, and performance checks
**Why:** required by `FR-007`, `NFR-004`, and related acceptance criteria.  
**Tasks:**
- add tests for skipping `*.generated.*`
- add tests for unsupported/unsafe no-op behavior
- add at least one large-document smoke/perf scenario
**Done when:** operational boundaries are test-covered.

### B-025 | Update public documentation
**Why:** required by `FR-005` and `NFR-005`.  
**Files:** `README.md`  
**Tasks:**
- document formatter philosophy
- document supported syntax families actually implemented
- document configuration surface
- document support boundary: one diagnostic, standard Roslyn severity config, generated code behavior, standard formatting ownership outside scope
**Done when:** README matches delivered behavior.

## Definition of Done

### Per syntax family
- shared analyzer and fixer go through the same rewriter path
- canonical output is documented by tests
- second pass produces no change
- comments survive in representative scenarios
- one nested scenario passes
- unsupported nearby syntax remains untouched

### For early preview
- Phases 1-3 are complete
- output is deterministic for implemented families
- shared-core architecture is in place
- README may describe preview scope, but must not claim requirements-complete MVP

### For requirements-complete MVP
- all syntax families required by `FR-009` are implemented
- tests cover analyzer, fixer, idempotence, trivia preservation, and nested scenarios per family
- generated-code skip behavior is verified
- README reflects actual delivered scope and constraints

## Traceability

- `FR-001`, `BR-001` -> B-001, all implementation items
- `FR-004` -> all implementation items
- `FR-005` -> B-025
- `FR-006`, `NFR-001`, `NFR-002`, `NFR-003` -> all family tasks plus their tests
- `FR-007`, `EC-001`, `EC-002` -> B-016, B-024
- `FR-008` -> B-010, B-011, B-012, B-013
- `FR-009`, `FR-011`, `FR-014` -> B-006 through B-024
- `FR-012`, `BR-004` -> B-008, B-025
- `FR-013` -> all canonical layout tasks

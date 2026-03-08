# Repository Maintainer | Opinionated C# Formatting Analyzer and Code Fix Package

> **Status:** Draft  
> **Date:** 2026-03-08  
> **Prepared by:** Repository maintainer with help of `solution-architect` skill, using github-copilot/gpt-5.4  
> **Based on:** [docs/journey/REQUIREMENTS.md](REQUIREMENTS.md), current repository structure, existing test corpus  
> **Audience:** Engineering lead, developers, DevOps  

## Summary

**This section is a concise TL;DR; summary that DOES NOT contain all details.**
- Build a single Roslyn analyzer/code-fix NuGet package in [src/CodeAnalysis.CSharp](../../src/CodeAnalysis.CSharp) around a shared normalization core, thin analyzers, thin code fixes, and a strict TDD rollout.
- Use one production project, one test project, explicit internal formatting contracts, xUnit v3 on Microsoft.Testing.Platform, and generic `Microsoft.CodeAnalysis.*.Testing` packages rather than deprecated framework-specific Roslyn testing packages.
- The main trade-off is higher up-front architecture work in exchange for determinism, analyzer/fixer parity, idempotence, and junior-friendly rule delivery.

## Background and Context

### Current Situation
The repository already contains a style philosophy and a large structural-honesty test corpus, but it does not yet have one deterministic implementation contract for a production formatter package. The current source project is nearly empty, the test project is present, and the repository is already constrained to a single [src/](../../src/) project and a single [tests/](../../tests/) project. The architecture therefore needs to establish a buildable, testable, low-ceremony foundation without introducing unnecessary project splits or runtime dependencies.

The architecture review found the following repo constraints and prior decisions:
- `net10.0`, `LangVersion=latest`, nullable enabled, central package management, warnings as errors in normal builds
- one production project: [src/CodeAnalysis.CSharp/CodeAnalysis.CSharp.csproj](../../src/CodeAnalysis.CSharp/CodeAnalysis.CSharp.csproj)
- one test project: [tests/CodeAnalysis.CSharp.Tests/CodeAnalysis.CSharp.Tests.csproj](../../tests/CodeAnalysis.CSharp.Tests/CodeAnalysis.CSharp.Tests.csproj)
- no Docker files, no Terraform/Bicep, no packaging pipeline yet
- `Roslynator.Analyzers` and `Roslynator.Formatting.Analyzers` are local development aids only and not part of the target architecture

### Goals and Benefits
- Deliver one NuGet package that contains all MVP analyzers and code fixes.
- Guarantee deterministic, canonical multiline layout for every supported syntax family.
- Keep configuration intentionally minimal and aligned with `.editorconfig` conventions.
- Preserve semantics, comments, disabled text, and meaningful trivia while fixing formatting.
- Make analyzer and code-fix behavior impossible to drift by design.
- Support junior-friendly, TDD-first implementation using small vertical slices.
- Work in IDEs, `dotnet build`, `dotnet format`, and CI without custom host infrastructure.

### Stakeholders
- Product owner: repository maintainer
- Solution architect / technical lead: architecture, rollout, guardrails
- Engineers implementing formatter rules and test infrastructure
- Downstream C# developers consuming the NuGet package
- CI / tooling maintainers responsible for package build and adoption

### Links
- [docs/journey/REQUIREMENTS.md](REQUIREMENTS.md)
- [docs/tests/RCS1271FixStructuralHonestyTests.cs](../tests/RCS1271FixStructuralHonestyTests.cs)
- [README.md](../../README.md)
- [docs/arch/formatter-flow.d2](../arch/formatter-flow.d2)
- Microsoft Learn: Roslyn analyzer/code-fix guidance
- Microsoft Learn: Microsoft.Testing.Platform overview
- Roslyn SDK `Microsoft.CodeAnalysis.Testing` README

## Constraints
- Use the current repository baseline: `net10.0`, `LangVersion=latest`, nullable enabled.
- Stay in one production project unless a later change request explicitly approves splitting.
- Produce one NuGet package directly from [src/CodeAnalysis.CSharp/CodeAnalysis.CSharp.csproj](../../src/CodeAnalysis.CSharp/CodeAnalysis.CSharp.csproj).
- Do not add new third-party runtime dependencies without explicit approval.
- Treat `Roslynator.*` packages as repository-local development aids only; they are not architectural dependencies.
- Generated files are skipped by default, including `*.generated.*` and files matched by configured generated-header markers.
- TDD is mandatory for each rule.
- Post-MVP GitHub Actions publishing, package signing, and contributor agreement workflow are explicitly deferred.
- The source file [docs/csharp-formatting-specification.md](../csharp-formatting-specification.md) was not present during architecture review; Appendix A in the requirements and the structural-honesty test corpus are therefore treated as the operative source inputs.

## Functional Requirements

### FR-001 | Must Have: Single NuGet package
The solution produces one NuGet package containing the analyzer assembly and its code fixes from the single production project.

### FR-002 | Must Have: Stable diagnostic contract per rule
Each supported rule exposes a stable diagnostic ID, title, documented canonical output, and default severity `Warning`.

### FR-003 | Must Have: Code fixes and FixAll
Each auto-fixable rule provides a `CodeFixProvider`; document-wide or solution-wide FixAll is supported when the fix is document-scoped and safe.

### FR-004 | Must Have: Shared normalization core
Analyzer and code-fix behavior must be driven by one normalization core so they cannot diverge.

### FR-005 | Must Have: Public documentation maintenance
[README.md](../../README.md) must describe formatter philosophy, configuration surface, supported rules, severities, options, suppressions, generated-file behavior, and evolving notes.

### FR-006 | Must Have: Deterministic formatting
The same syntax tree and options must always produce the same normalization result.

### FR-007 | Must Have: Idempotent formatting
Formatting already formatted code produces no further changes.

### FR-008 | Must Have: One canonical multiline layout
Supported syntax forms have exactly one canonical multiline layout; acceptable legacy variants are not preserved.

### FR-009 | Must Have: Semantic and trivia preservation
Semantics, comments, disabled text, and meaningful trivia must be preserved unless a documented rule intentionally changes whitespace placement around them.

### FR-010 | Must Have: Explicit handling of unsupported or unsafe cases
If an unsafe or unsupported construct is discovered during implementation, it must become an explicit tracked decision; no silent behavior is allowed.

### FR-011 | Must Have: Generated code exclusion
Generated code is excluded from diagnostics and fixes by default; `*.generated.*` is always treated as generated.

### FR-012 | Must Have: Configurable generated-header markers
MVP supports a custom `.editorconfig` setting for generated-header markers with a default list of common auto-generated header patterns.

### FR-013 | Must Have: Source-level suppression comments
MVP supports `//ASCA disable <rule-id>`, `//ASCA restore <rule-id>`, and `//ASCA once <rule-id>` and documents standard Roslyn suppression paths.

### FR-014 | Must Have: Max line length option
MVP supports `max_line_length` with default `120`.

### FR-015 | Must Have: Indentation from editorconfig
MVP honors `.editorconfig` `indent_style` and `indent_size`, defaulting to spaces and `4` when absent.

### FR-016 | Must Have: Line ending behavior from editorconfig
MVP honors `.editorconfig` line ending settings and otherwise infers the majority style within the formatted block.

### FR-017 | Must Have: Standard severity configuration
Rule severities remain configurable through standard Roslyn and `.editorconfig` mechanisms only.

### FR-018 | Must Have: No preserve-input formatting mode
MVP does not provide a mode that preserves existing line breaks or token placement.

### FR-019 | Won't Have: No relaxed compatibility mode in MVP
Any future relaxed compatibility mode is out of scope until proven necessary.

### FR-020 | Must Have: ASCA0001 line length orchestration
The package implements line-length enforcement and delegates actual shortening to syntax-specific canonical rewrites.

### FR-021 | Must Have: ASCA0002 multiline declaration layout
Method, constructor, indexer, local-function, and delegate declaration headers are normalized to one parameter per line when multiline.

### FR-022 | Must Have: ASCA0003 multiline invocation-like layout
Invocations, object creation arguments, attributes, anonymous object arguments, and constructor initializer arguments share one multiline argument-list strategy.

### FR-023 | Must Have: ASCA0004 multiline chain layout
Multiline member-access and invocation chains use leading-dot continuation style.

### FR-024 | Must Have: ASCA0005 and ASCA0006 boolean and condition layout
Conditional and boolean expressions use leading operators and shared multiline expression rules across supported control-flow and expression contexts.

### FR-025 | Must Have: ASCA0007 multiline string concatenation layout
Multiline `+` concatenation uses leading `+` and preserves string content semantics for supported string forms.

### FR-026 | Must Have: ASCA0008 and ASCA0009 expression-body and lambda layout
Expression-bodied members, lambdas, and anonymous methods use canonical arrow and body placement rules.

### FR-027 | Must Have: ASCA0010 multiline initializer layout
Object, collection, anonymous object, record, `with`, tuple, array, and collection expression initializers share one canonical multiline expansion strategy.

### FR-028 | Must Have: ASCA0011 value-anchor structural honesty
Assignments, equals-value clauses, and `return` expressions use the value-anchor rule where multiline values start on the next line under the owner anchor.

### FR-029 | Must Have: Analyzer pass and fail tests for each MVP rule
Each MVP rule requires explicit compliant and non-compliant analyzer tests.

### FR-030 | Must Have: Code-fix coverage for each MVP rule
Each MVP rule requires fixer tests for normal cases, comment preservation, malformed layout normalization, and suppression boundaries when applicable.

### FR-031 | Must Have: Idempotence test for each MVP rule
Each MVP rule requires at least one idempotence test.

### FR-032 | Must Have: Cross-cutting option and suppression tests
Indentation, line endings, generated-header skip logic, and source-level suppressions must have dedicated tests.

### FR-033 | Must Have: Expanded syntax coverage tests
Nested structures, mixed constructs, and trivia-preserving scenarios must be covered explicitly.

### FR-034 | Should Have: Future-scope constructs tracked explicitly
Future-scope behavior should be represented as pending or skipped tests rather than left implicit.

## Assumptions

### A-001: Repository-level .editorconfig covers basic whitespace rules
**Details:** Standard SDK and `.editorconfig` formatting remains responsible for simple whitespace and brace placement outside custom rule scope.  
**Impact:** If this assumption fails, the custom package may be pressured to absorb non-MVP whitespace concerns.  
**Mitigation:** Keep non-MVP concerns explicitly out of rule scope and add them only through approved change requests.

### A-002: One canonical style is more valuable than preserving legacy layouts
**Details:** The product optimizes for deterministic output rather than migration comfort.  
**Impact:** Some downstream adopters may experience noisy initial diffs.  
**Mitigation:** Roll out rule-by-rule, provide clear documentation, and leave future compatibility modes outside MVP unless separately approved.

### A-003: Structural-honesty tests are discovery input, not final contract
**Details:** Existing tests may contain tolerated shapes that are no longer acceptable in the final package.  
**Impact:** Some historical tests will need to be rewritten to reflect the approved canonical style.  
**Mitigation:** Treat Appendix A and this specification as the source of truth for future test updates.

### A-004: Shared normalization contracts can remain internal implementation details
**Details:** The architecture defines explicit conceptual contracts such as `FormattingContext` and `RewritePlan`, but final class names can change.  
**Impact:** Implementation naming may differ from the document.  
**Mitigation:** Keep contract meanings stable even if concrete type names evolve.

### A-005: The missing source document does not block architecture
**Details:** [docs/csharp-formatting-specification.md](../csharp-formatting-specification.md) was not present during architecture review.  
**Impact:** Some rationale must be inferred from the requirements appendix and the structural-honesty tests.  
**Mitigation:** Treat [docs/journey/REQUIREMENTS.md](REQUIREMENTS.md) and the test corpus as authoritative until the missing file is restored.

### A-006: xUnit v3 plus Microsoft.Testing.Platform is acceptable for the repo
**Details:** The testing stack is modern and supported, but some external tooling is still catching up to MTP.  
**Impact:** Some older CI or IDE integration paths may require fallback guidance.  
**Mitigation:** Keep `dotnet test` as the default command path and document that VSTest fallback remains a tooling choice, not a test-code change.

### A-007: Unsafe constructs will be discovered incrementally
**Details:** The product owner does not expect unsupported or unsafe constructs to dominate MVP; if discovered, they become explicit implementation decisions.  
**Impact:** Minor scope clarifications may emerge while rules are implemented.  
**Mitigation:** Track discoveries as ADR or backlog items and avoid silent behavior.

## Non-Functional Requirements / Architecture Characteristics
Non-functional requirements with IDs (NFR-001, NFR-002, ...) according to the example:

### NFR-001 | Determinism: Stable second-pass output
**Details:** Formatting the same document twice with the same options must produce byte-identical output.  
**Target:** No text change on the second application of the same fix.  
**Measurement:** Rule-level idempotence tests and mixed-rule integration tests.

### NFR-002 | Semantic Safety: No behavior changes
**Details:** Code fixes must not introduce new compilation errors in supported scenarios.  
**Target:** No new compile errors in the rule-specific corpus after applying fixes.  
**Measurement:** Analyzer/code-fix tests and compiler diagnostic assertions in test cases.

### NFR-003 | Trivia Preservation: Preserve comments and disabled text
**Details:** Comments and meaningful trivia remain attached to the same logical construct.  
**Target:** All dedicated trivia-preservation tests pass.  
**Measurement:** Explicit comment-preservation and suppression-boundary tests.

### NFR-004 | Performance: Fast single-document fixing
**Details:** A 2,000-line document should be fixed quickly enough for IDE and CI use.  
**Target:** Under 1 second on a standard developer machine in Release build.  
**Measurement:** Timed integration tests in CI/local test runs.

### NFR-005 | Compatibility: Latest language baseline only
**Details:** The package targets the repository language baseline only.  
**Target:** `net10.0` and `LangVersion=latest`.  
**Measurement:** Build configuration and parser options in tests.

### NFR-006 | Maintainability: Shared primitive architecture
**Details:** Rules should be built from reusable formatting primitives instead of bespoke rewriters.  
**Target:** New syntax families consume shared primitives and shared eligibility logic.  
**Measurement:** Code review against architectural boundaries and ADR compliance.

### NFR-007 | Operability: Standard Roslyn consumption only
**Details:** Consumers install a standard analyzer NuGet package; no custom host or runtime is required.  
**Target:** Works in IDEs, `dotnet build`, FixAll, and standard package restore/build flows.  
**Measurement:** End-to-end package smoke tests and sample consumer verification.

### NFR-008 | Cost: Minimal dependency footprint
**Details:** No new third-party runtime dependencies are introduced for MVP.  
**Target:** Only Roslyn product packages are added to the production project.  
**Measurement:** Project file review and package inventory.

### NFR-009 | Testability: Full MVP rule coverage
**Details:** Every MVP rule must be verifiable through analyzer, fixer, suppression, and idempotence tests.  
**Target:** 100% of MVP rules covered by the required test pattern.  
**Measurement:** Test inventory tracking per rule.

## Architecture Drivers / ASRs
Architecture-significant requirements, with IDs (ASR-001, ASR-002, ...) and priority (1 - Critical, 2 - High, 3 - Medium, 4 - Low), according to the example:

### ASR-001 | 1: Deterministic canonical formatting engine
**Details:** The formatter must always derive the same canonical shape from the same syntax and options.  
**Rationale:** This is the product's core promise and drives the need for a central normalization model.

### ASR-002 | 1: Semantic and trivia safety over aggressive coverage
**Details:** Safety is more important than broad but brittle rewriting.  
**Rationale:** The package must be trusted in IDE and CI workflows.

### ASR-003 | 1: Analyzer and fixer parity by design
**Details:** Diagnostics and fixes must share the same normalization logic.  
**Rationale:** Prevents drift, contradictory behavior, and conflicting fixes.

### ASR-004 | 2: Idempotent rewriting and stable FixAll behavior
**Details:** Document and FixAll operations must converge to a stable state quickly.  
**Rationale:** Stable diffs and predictable automation depend on it.

### ASR-005 | 2: Minimal configuration surface
**Details:** MVP exposes only width plus standard indentation and line-ending inputs, plus operational controls for generated code and suppressions.  
**Rationale:** Too many options reintroduce style debates.

### ASR-006 | 2: TDD-first vertical slices
**Details:** Shared primitives and rule adapters are delivered incrementally with required tests.  
**Rationale:** Reduces architecture risk and supports junior-friendly delivery.

### ASR-007 | 3: Standard Roslyn and NuGet operability
**Details:** The package must remain a normal analyzer/code-fix package for the .NET ecosystem.  
**Rationale:** Avoids unnecessary operational complexity and custom tooling.

## Alternatives, Decisions and Trade-off Analysis
Considered and Rejected, rationale, pros and cons, with IDs (ADR-001, ADR-002, ...) according to the example:

### ADR-001: Single production project and single package
**Context:** The repository already uses one [src/](../../src/) project and one [tests/](../../tests/) project, and the requirements call for a single distributable package.

**A**: Keep one production project in [src/CodeAnalysis.CSharp](../../src/CodeAnalysis.CSharp) and pack directly from it.  
**Pros:** Lowest ceremony, fits repo constraints, easy onboarding, smallest build surface.  
**Cons:** Requires strong internal folder and namespace discipline.

~~B~~: Split the production code into multiple internal projects before MVP.  
**Pros:** Stronger physical isolation.  
**Cons:** Higher setup overhead, more package/build complexity, worse fit for current repo shape.

**Decision | Picked Option:** A single production project is approved unless a later change request explicitly reopens project splitting.

### ADR-002: Shared normalization core with thin rule adapters
**Context:** Analyzer and code-fix parity is a critical driver.

**A**: Central normalization core plus thin analyzers and thin code fixes.  
**Pros:** Best determinism, parity, idempotence, and reuse.  
**Cons:** Requires up-front shared abstractions.

~~B~~: Independent analyzer and fixer logic per rule.  
**Pros:** Faster first proof of concept.  
**Cons:** High drift risk, duplicated logic, poor long-term maintainability.

**Decision | Picked Option:** Use a shared normalization pipeline with rule-specific trigger and metadata adapters.

### ADR-003: Syntax-first rewrite planning instead of direct text patching
**Context:** The package must preserve semantics and trivia while handling complex nested syntax.

**A**: Build a rewrite plan from syntax and trivia-aware primitives, then apply Roslyn-based document changes.  
**Pros:** Stronger semantic safety, easier reasoning, better support for nested constructs.  
**Cons:** More AST work up front.

~~B~~: Use direct text-span replacement as the main implementation strategy.  
**Pros:** Simpler for trivial cases.  
**Cons:** Fragile around comments, trivia, nesting, and FixAll.

**Decision | Picked Option:** Use syntax-first rewrite planning and Roslyn document updates; direct text editing is allowed only as an internal implementation detail behind the rewrite plan when proven safe.

### ADR-004: Innermost-first normalization with outward stabilization
**Context:** Appendix A defines the priority order for overlapping formatting concerns.

**A**: Normalize the innermost offending construct, then re-evaluate parents until stable.  
**Pros:** Matches the requirements, reduces conflicting fixes, improves idempotence.  
**Cons:** Requires careful parent re-evaluation rules.

~~B~~: Normalize top-down in one broad pass.  
**Pros:** Simpler conceptual traversal.  
**Cons:** More conflicting transforms and harder stabilization.

**Decision | Picked Option:** Use innermost-first normalization with explicit stabilization rules.

### ADR-005: Central eligibility gate
**Context:** Generated-file detection, suppression comments, malformed syntax handling, and disabled regions are cross-cutting concerns.

**A**: One reusable eligibility service used by analyzers and code fixes.  
**Pros:** Consistent behavior, lower bug risk, simpler rule adapters.  
**Cons:** Requires shared context plumbing.

~~B~~: Let each rule implement its own skip logic.  
**Pros:** Slightly simpler per-rule prototypes.  
**Cons:** Inconsistent behavior and repeated mistakes.

**Decision | Picked Option:** All skip and suppression decisions flow through a centralized eligibility gate.

### ADR-006: Reusable formatting primitives over bespoke rewriters
**Context:** MVP covers many syntax families that share the same structural principles.

**A**: Implement reusable primitives for list layout, chain layout, leading-operator layout, anchor/value layout, and initializer layout.  
**Pros:** Smaller diffs, better reuse, easier extension for MVP syntax expansion.  
**Cons:** Requires careful primitive design.

~~B~~: Write one custom rewriter per rule.  
**Pros:** Localized initial development.  
**Cons:** High duplication and inconsistent edge-case handling.

**Decision | Picked Option:** Use reusable formatting primitives as the architectural backbone.

### ADR-007: Modern test stack with xUnit v3, Microsoft.Testing.Platform, and generic Roslyn testing packages
**Context:** The repository needs a modern test runner and standard analyzer/code-fix verification support.

**A**: Use `xunit.v3` with Microsoft.Testing.Platform and generic `Microsoft.CodeAnalysis.*.Testing` packages.  
**Pros:** Modern runner, good .NET 10 fit, supported MTP path, avoids deprecated Roslyn framework-specific testing packages.  
**Cons:** Some ecosystem integrations are newer than long-established VSTest paths.

~~B~~: Keep TUnit-based test infrastructure.  
**Pros:** Already present in the repo.  
**Cons:** Less aligned with the mainstream Roslyn analyzer-testing examples and verifier patterns desired for this solution.

~~C~~: Use deprecated Roslyn `.XUnit` testing packages.  
**Pros:** Familiar historical examples.  
**Cons:** Deprecated and no longer maintained.

**Decision | Picked Option:** Use `xunit.v3` plus Microsoft.Testing.Platform and the generic Roslyn testing packages; do not adopt deprecated `Microsoft.CodeAnalysis.*.Testing.XUnit` or `Microsoft.CodeAnalysis.Testing.Verifiers.XUnit` packages.

### ADR-008: Pack directly from the main production project
**Context:** The package shape is simple and already constrained to one project.

**A**: Configure packaging directly in [src/CodeAnalysis.CSharp/CodeAnalysis.CSharp.csproj](../../src/CodeAnalysis.CSharp/CodeAnalysis.CSharp.csproj).  
**Pros:** Simple, transparent, minimal maintenance.  
**Cons:** Packaging metadata lives in the same project file as source settings.

~~B~~: Add a dedicated packaging project.  
**Pros:** Separate packaging concerns.  
**Cons:** Unnecessary extra layer for MVP.

**Decision | Picked Option:** Pack directly from the production project.

### ADR-009: ASCA0011 as the first vertical slice
**Context:** The value-anchor rule exercises the central structural-honesty behavior shared across multiple syntax families.

**A**: Deliver `ASCA0011` first after shared infrastructure.  
**Pros:** Validates anchors, multiline ownership, nested rewrite planning, trivia handling, and idempotence early.  
**Cons:** Slightly more complex than starting with a simpler list-only rule.

~~B~~: Start with a narrower rule such as declarations or invocations.  
**Pros:** Smaller first feature.  
**Cons:** Less representative of the hardest cross-cutting value-layout behavior.

**Decision | Picked Option:** Use `ASCA0011` as the first complete rule slice.

## Architectural Specification

### Overview
The solution is a single Roslyn analyzer/code-fix package implemented in one production project. Internally, it is organized into modules that separate rule metadata, option resolution, eligibility checks, normalization planning, analyzer adapters, and code-fix adapters. The architecture intentionally treats formatting as a deterministic normalization problem rather than a set of unrelated text edits.

The core processing path is:
1. A syntax trigger identifies a candidate node.
2. The eligibility gate decides whether the file, region, and node are analyzable/fixable.
3. A formatting context resolves options, line endings, generated-file state, and suppression state.
4. A shared primitive or rule adapter asks the normalization core for a canonical rewrite plan.
5. If the node is non-compliant, the analyzer reports a diagnostic from shared rule metadata.
6. The code fix applies the same rewrite plan and re-evaluates outward until the document is stable.

### Diagrams
- Data flow / sequence: [docs/arch/formatter-flow.d2](../arch/formatter-flow.d2) -> [formatter-flow.svg](../arch/formatter-flow.svg)

### Components and Responsibilities
- `Rules`
  - Own diagnostic IDs, titles, categories, severities, help text, supported syntax families, and rule-to-primitive mapping.
- `Configuration`
  - Bind `.editorconfig` values into a normalized `FormattingContext`.
  - Resolve `max_line_length`, indentation, line-ending policy, generated-header markers, and severity-related metadata.
- `Eligibility`
  - Detect generated files, `*.generated.*`, configured header markers, malformed syntax, disabled regions, and `//ASCA` suppression state.
- `Normalization`
  - Host the shared canonicalization engine.
  - Expose conceptual contracts such as `FormattingContext`, `SyntaxTrigger`, `RewritePlan`, `RuleOutcome`, and reusable primitives.
- `Analysis`
  - Register syntax-node actions and call shared normalization logic to determine compliance.
- `Fixes`
  - Register code actions and FixAll support, apply rewrite plans, and stop when the document is stable.
- `Tests`
  - Live only in the test project and provide verifier helpers, common references, option helpers, and timing assertions.
- `Documentation`
  - Keep [README.md](../../README.md) synchronized with supported rules, suppressions, and configuration contracts.

### Tech Stack

| Area | Technology | Version | Justification | Alternatives Considered |
| --- | --- | --- | --- | --- |
| Production language/runtime | .NET / C# | `net10.0`, `LangVersion=latest` | Existing repo baseline; required by constraints and intended latest-language-only support | Older TFMs and language versions were rejected by requirements |
| Analyzer APIs | `Microsoft.CodeAnalysis.CSharp` | `5.3.0-2.final` | Latest available Roslyn C# package selected by product-owner direction; keeps the analyzer on the newest Roslyn line for current language support | Older Roslyn versions were rejected because they increase mismatch risk with current language features |
| Code-fix/workspace APIs | `Microsoft.CodeAnalysis.CSharp.Workspaces` | `5.3.0-2.final` | Matching latest available workspace package selected by product-owner direction; required for document transforms and FixAll flows | Lower versions were rejected because the Roslyn SDK README explicitly warns about version conflicts for newer analyzers |
| Test framework | `xunit.v3` | `3.2.2` | Latest stable xUnit line with Microsoft.Testing.Platform support; strong ecosystem familiarity | `xunit` v2 `2.9.3` was rejected because the product owner chose latest xUnit plus MTP where possible |
| Test runner integration | `xunit.v3.runner.msbuild` | `3.2.2` | Latest stable xUnit v3 runner package; standard build integration path | Older runner packages and VSTest-only setup were rejected as less aligned with the chosen test direction |
| Test platform | `Microsoft.Testing.Platform` | `2.1.0` | Latest stable MTP; supported by Microsoft docs and xUnit v3 guidance; good fit for .NET 10 | VSTest remains viable as tooling fallback but is not the target architecture |
| Analyzer testing | `Microsoft.CodeAnalysis.CSharp.Analyzer.Testing` | `1.1.3` | Latest maintained generic Roslyn analyzer test package; replaces deprecated framework-specific packages | `Microsoft.CodeAnalysis.CSharp.Analyzer.Testing.XUnit` `1.1.2` was rejected because NuGet marks it deprecated and legacy |
| Code-fix testing | `Microsoft.CodeAnalysis.CSharp.CodeFix.Testing` | `1.1.3` | Latest maintained generic Roslyn code-fix test package; supports analyzer+fix verification and FixAll scenarios | `Microsoft.CodeAnalysis.CSharp.CodeFix.Testing.XUnit` `1.1.2` was rejected because it is deprecated and no longer maintained |
| Optional isolated mocking | `NSubstitute` | `5.3.0` | Already present in the repo and acceptable for limited helper tests if needed | Not a core testing dependency; should be removed if it proves unnecessary |

Trade-offs at expected scale:
- Roslyn `5.3.0-2.final` provides the selected newest API surface for latest-language analyzer work, but requires careful workspace-version alignment in tests.
- xUnit v3 plus MTP is the modern path and is explicitly supported by Microsoft docs, but some legacy integrations may still prefer VSTest.
- Generic Roslyn testing packages are maintained, while framework-specific `.XUnit` variants are deprecated; the architecture therefore prefers generic packages plus normal xUnit test methods.

### Storage and Data Models
Data stores, schemas, retention, and lifecycle.

This solution has no persistent runtime storage, database, queue, or external state. All data models are in-memory and scoped to a Roslyn analysis or code-fix operation.

Core in-memory models:

| Model | Purpose | Key Fields |
| --- | --- | --- |
| `FormattingRuleDefinition` | Rule metadata used by analyzer and code fix | DiagnosticId, Title, DefaultSeverity, SupportedSyntax, CanonicalDescription |
| `FormattingContext` | Fully resolved formatting environment for one document or node | MaxLineLength, IndentStyle, IndentSize, LineEnding, GeneratedState, SuppressionState |
| `SyntaxTrigger` | Captures why a node is a candidate for a rule | SyntaxKinds, ParentContext, WidthExceeded, Exclusions |
| `RewritePlan` | Canonical layout decision before applying text changes | AnchorNode, TargetNode, LineBreaks, IndentationOps, TokenPlacementOps |
| `RuleOutcome` | Shared compliance result returned to analyzers and fixes | IsCompliant, DiagnosticSpan, RewritePlan, Reason |
| `SuppressionState` | Effective state for `//ASCA` comments at a location | DisabledRuleIds, OnceRuleIds, SourceLineMap |
| `GeneratedFileDecision` | Skip status and reason | IsGenerated, DetectionReason |

Lifecycle and flow:
- Models are created per analysis/fix run.
- `FormattingContext` and `SuppressionState` may be cached per document during a single run.
- `RewritePlan` is ephemeral and must not be persisted across edits.
- No retention or backup strategy is required beyond source control because there is no runtime data store.

### Interfaces and Contracts
#### Contracts

**Diagnostic contract**
Each rule publishes a stable Roslyn diagnostic descriptor using shared metadata.

```csharp
public sealed record FormattingRuleDefinition
{
    public required string DiagnosticId { get; init; }

    public required string Title { get; init; }

    public required string MessageFormat { get; init; }

    public DiagnosticSeverity DefaultSeverity { get; init; } = DiagnosticSeverity.Warning;

    public required ImmutableArray<SyntaxKind> SupportedSyntaxKinds { get; init; }

    public required string CanonicalDescription { get; init; }
}
```

Contract notes:
- `DefaultSeverity` defaults to `Warning` in the contract definition.
- IDs `ASCA0001` through `ASCA0011` are reserved for MVP.
- Future rules must not reuse or repurpose existing IDs.

**Formatting context contract**
The normalization core must receive resolved options instead of querying raw config directly.

```csharp
public sealed record FormattingContext
{
    public int MaxLineLength { get; init; } = 120;

    public IndentStyle IndentStyle { get; init; } = IndentStyle.Space;

    public int IndentSize { get; init; } = 4;

    public string? LineEnding { get; init; }

    public required GeneratedFileDecision GeneratedDecision { get; init; }

    public required SuppressionState SuppressionState { get; init; }
}
```

Contract notes:
- Default values are encoded in the contract definition only for settings that the specification explicitly defines: `MaxLineLength = 120`, `IndentStyle = Space`, `IndentSize = 4`.
- `LineEnding` may be `null`; if `end_of_line` is absent, line ending is inferred from the majority line style within the formatted block.

**EditorConfig contract**
The following settings are part of the package contract:

```ini
[*.cs]
max_line_length = 120
indent_style = space
indent_size = 4
end_of_line = lf
asca_generated_header_markers = <auto-generated|<autogenerated|This code was generated by a tool.|This file was auto-generated
dotnet_diagnostic.ASCA0001.severity = warning
```

Contract notes:
- `max_line_length` is formatter-specific and defaults to `120`.
- `indent_style`, `indent_size`, and `end_of_line` are standard `.editorconfig` inputs.
- `asca_generated_header_markers` is the custom package option for generated-header detection.
- Generated-header markers are matched against the file header only, not arbitrary interior comments.

**Suppression comment contract**

```text
//ASCA disable ASCA0003
//ASCA restore ASCA0003
//ASCA once ASCA0003
```

Contract notes:
- Parsing is trivia-based, deterministic, and source-order dependent.
- `disable` opens a disabled region for the rule from the comment line onward until a matching `restore` is encountered, or until end of file if no matching `restore` exists.
- `once` suppresses the next matching diagnostic occurrence for that rule within the effective scope.
- Standard Roslyn suppressions such as `#pragma warning disable` and `[SuppressMessage]` remain supported and must be documented.

**Rewrite plan contract**

```csharp
public sealed record RewritePlan(
    SyntaxNode AnchorNode,
    SyntaxNode TargetNode,
    ImmutableArray<LayoutOperation> Operations,
    bool RequiresParentReevaluation
);
```

Contract notes:
- A plan describes the canonical outcome, not an imperative text-edit script.
- Plans are applied innermost-first.
- Parent re-evaluation stops when the document reaches a stable state.

### Security Design
This is a library package, not a networked service. The security design therefore focuses on safe code transformation and supply-chain hygiene rather than identity or perimeter controls.

Security decisions:
- No new third-party runtime dependencies for MVP.
- Analyzer/code-fix logic is limited to local Roslyn analysis and document rewriting.
- Generated code is skipped by default.
- Malformed or ambiguous scenarios must resolve to explicit implementation decisions rather than silent risky rewrites.
- Post-MVP package signing remains deferred but is tracked in the implementation evolution plan.

Compliance and audit notes:
- Diagnostic IDs, severities, and suppression mechanisms are part of the public contract and must be documented.
- The package must remain reviewable through source control, deterministic tests, and release notes.

### Infrastructure & Deployment
Deployment target:
- One NuGet analyzer package produced directly from [src/CodeAnalysis.CSharp/CodeAnalysis.CSharp.csproj](../../src/CodeAnalysis.CSharp/CodeAnalysis.CSharp.csproj)

Build and release flow:
- Local developer workflow: `dotnet restore`, `dotnet build`, `dotnet test`, `dotnet pack`
- CI target after MVP: GitHub Actions pipeline for restore, build, test, and package publish
- Distribution target: NuGet.org package consumption by downstream solutions and IDEs

Operational decisions:
- The package remains a standard Roslyn analyzer/code-fix package with no custom host layer.
- Release readiness requires passing tests, package smoke verification, and README rule-catalogue updates.
- Package signing is deferred post-MVP but remains an explicit future delivery item.

### Testing Strategy
Test strategy is based on xUnit v3 plus Microsoft.Testing.Platform and generic Roslyn analyzer/code-fix testing packages.

Technology choices:
- `xunit.v3` `3.2.2`
- `xunit.v3.runner.msbuild` `3.2.2`
- `Microsoft.Testing.Platform` `2.1.0` through xUnit v3 integration
- `Microsoft.CodeAnalysis.CSharp.Analyzer.Testing` `1.1.3`
- `Microsoft.CodeAnalysis.CSharp.CodeFix.Testing` `1.1.3`
- `Microsoft.CodeAnalysis.CSharp.Workspaces` `5.3.0-2.final` explicitly referenced in the test project to match the analyzer project's Roslyn version and avoid version conflicts documented by the Roslyn SDK

Important testing note:
- Do not use deprecated `Microsoft.CodeAnalysis.*.Testing.XUnit` or `Microsoft.CodeAnalysis.Testing.Verifiers.XUnit` packages.

Test layers:
- Unit tests
  - Option binding
  - Generated-file detection
  - header-marker matching
  - suppression parsing and state evaluation
  - width calculation
  - line-ending inference
  - primitive planning logic where practical
- Analyzer tests
  - compliant code produces no diagnostic
  - non-compliant code produces the expected diagnostic and location
- Code-fix tests
  - expected fixed output for one diagnostic
  - expected output after FixAll where supported
  - no additional fixable diagnostics remain after fixing
- Integration tests
  - nested and mixed constructs across multiple rules
  - line-ending and indentation fallbacks
  - generated-file skip behavior
  - suppression boundaries
  - timing assertions for the 2,000-line target

Junior-friendly rule test pattern:
1. analyzer pass test
2. analyzer fail test
3. code-fix test
4. trivia-preservation test
5. suppression test
6. idempotence test
7. FixAll test

Coverage policy:
- Every MVP rule requires the full pattern above unless a specific item is not applicable and the reason is documented.
- `VerifyCodeFixAsync` style tests are preferred whenever a rule has a code fix because they verify analyzer behavior, fix behavior, and post-fix cleanliness together.

Microsoft.Testing.Platform setup:
- The test project should enable xUnit v3 runner integration with Microsoft.Testing.Platform.
- Keep `dotnet test` as the default local and CI command path.

## Implementation and Evolution Plan

### Phase 1 | MVP foundation and first vertical slice | Effort: M
Scope:
- Add production Roslyn dependencies and modern test dependencies.
- Configure packaging in [src/CodeAnalysis.CSharp/CodeAnalysis.CSharp.csproj](../../src/CodeAnalysis.CSharp/CodeAnalysis.CSharp.csproj).
- Replace current test dependencies with xUnit v3 and generic Roslyn testing packages.
- Establish folders/namespaces: `Rules`, `Configuration`, `Eligibility`, `Normalization`, `Analysis`, `Fixes`.
- Implement rule metadata, formatting context, generated-file detection, suppression parsing, and line-ending inference.
- Deliver `ASCA0011` end-to-end with full test pattern and FixAll support.

Junior-sized tasks:
1. Add package references and test runner properties.
2. Create diagnostic ID constants and rule metadata container.
3. Create `FormattingContext` and option-binding tests.
4. Implement `*.generated.*` detection with tests.
5. Implement default header-marker matching with tests.
6. Implement custom `asca_generated_header_markers` parsing with tests.
7. Implement `//ASCA disable/restore/once` parser with unit tests.
8. Build verifier helper types for analyzer and code-fix tests.
9. Add `ASCA0011` analyzer pass/fail tests.
10. Implement `ASCA0011` rewrite plan and code fix.
11. Add `ASCA0011` trivia, suppression, idempotence, and FixAll tests.
12. Update [README.md](../../README.md) with initial rule and configuration docs.

### Phase 2 | Shared primitives and remaining MVP rules | Effort: L
Scope:
- Deliver primitive families and consuming rules in approved order.
- Keep README rule catalogue synchronized.

Primitive and rule order:
1. Shared list-layout primitive
2. `ASCA0002` declaration layout
3. `ASCA0003` invocation-like layout
4. Shared chain primitive
5. `ASCA0004` chain layout
6. Shared leading-operator primitive
7. `ASCA0005` condition layout
8. `ASCA0006` boolean expression layout
9. Shared initializer primitive
10. `ASCA0010` initializer layout
11. Shared arrow/body primitive
12. `ASCA0008` expression-bodied member layout
13. `ASCA0009` lambda and anonymous method layout
14. Shared string-concatenation primitive
15. `ASCA0007` string concatenation layout
16. Width orchestration for `ASCA0001`

Junior-sized repeating tasks per primitive family:
1. Add primitive contract and unit tests.
2. Add analyzer pass/fail tests for the first consuming rule.
3. Implement rewrite planning for the primitive.
4. Implement code fix for the consuming rule.
5. Add trivia-preservation tests.
6. Add suppression tests.
7. Add idempotence tests.
8. Add FixAll tests.
9. Update README rule table.

### Phase 3 | Hardening, packaging, and release readiness | Effort: M
Scope:
- Add mixed-rule integration tests and timing assertions.
- Add cross-cutting tests for indent and line-ending defaults and fallbacks.
- Review rule interactions and stabilize innermost-first behavior.
- Finalize package metadata and README sections.
- Produce MVP release candidate package.

Junior-sized tasks:
1. Add mixed-rule integration tests for nested calls inside value anchors.
2. Add integration tests for generated-file skip logic.
3. Add timing assertion tests for representative large documents.
4. Add package metadata fields and pack smoke tests.
5. Review README completeness against supported rules.

### Phase 4 | Post-MVP deferred work | Effort: S
Scope:
- GitHub Actions package build and publish pipeline.
- Certificate signing preparation and rollout.
- Contributor agreement / onboarding workflow if needed.
- Approved phase-2 syntax work after the open question is resolved.

### Definition of Done per rule
- Diagnostic ID, title, and message are registered in shared rule metadata.
- Analyzer pass test exists.
- Analyzer fail test exists.
- Code-fix test exists.
- Trivia-preservation test exists.
- Suppression test exists.
- Idempotence test exists.
- FixAll test exists when the rule is document-scoped and safe.
- README rule entry is updated.
- Mixed/nested coverage is added if the rule participates in shared primitives already used elsewhere.

### Evolution plan
- Keep future-scope syntax out of implementation until a dedicated rule contract and test suite are approved.
- Use the same shared primitive strategy for future rules instead of introducing one-off rewriters.
- Revisit package signing and publishing automation only after MVP rule quality is achieved.

## Risks
Risks with IDs (R-001, R-002, ...), Likelihood (No, Low, Medium, High) and Impact (No, Low, Medium, High), according to the example:

### R-001 | Medium | High: Rule interactions create conflicting fixes
**Details:** Overlapping rules may try to reshape the same construct differently.  
**Mitigation:** Shared normalization core, innermost-first stabilization, and mandatory idempotence tests.

### R-002 | Medium | High: Trivia movement breaks readability or safety
**Details:** Comments and disabled text are easy to mishandle in formatting scenarios.  
**Mitigation:** Central eligibility gate, trivia-aware rewrite planning, and dedicated trivia-preservation tests for each rule.

### R-003 | Medium | Medium: Microsoft.Testing.Platform integration gaps in some environments
**Details:** MTP is the modern direction, but not every legacy integration path is equally mature.  
**Mitigation:** Keep `dotnet test` as the default command path and document fallback runner guidance if needed.

### R-004 | Medium | Medium: Roslyn test package version mismatch with analyzer Roslyn version
**Details:** Generic Roslyn testing packages may indirectly reference older workspaces packages.  
**Mitigation:** Override `Microsoft.CodeAnalysis.CSharp.Workspaces` in the test project to `5.3.0-2.final` to match the production Roslyn version.

### R-005 | Medium | High: Option creep reintroduces style debates
**Details:** Pressure may grow to add preserve-input or relaxed formatting modes.  
**Mitigation:** Keep MVP option surface fixed and require explicit approved changes for any expansion.

### R-006 | Medium | Medium: Missing documentation drifts from implementation
**Details:** The rule catalogue and suppression docs can lag behind code.  
**Mitigation:** Include README updates in the Definition of Done for every rule.

### R-007 | Low | Medium: The missing source document hid intent not captured elsewhere
**Details:** The absent formatting specification file may have historical rationale not reflected in the current requirements.  
**Mitigation:** Treat discovered discrepancies as explicit change requests rather than informal overrides.

## Open Questions

### OQ-001 | Product owner | Before M5: Which future-scope syntax family becomes Phase 2 after MVP
Which future-scope constructs should be prioritized first after the expanded MVP: directives/documentation trivia handling, leading `=>` layouts, leading `=` layouts, or broader interpolation layout rules?

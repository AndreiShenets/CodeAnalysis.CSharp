---
metadata:
  createdAt: 2026-03-21
  preparedBy: Repository maintainer with help of `arch-requirement-analyst` skill, using github-copilot/gpt-5.4
---
# Opinionated C# Structural Honesty Analyzer and Code Fix Package

## Summary

- **Item:** Deliver the MVP requirements baseline for the opinionated C# structural-honesty formatter package
- **Business outcome:** Establish a clear, implementable, and testable product baseline that matches the intended architecture and current repository foundation
- **Change type:** Transitional baseline - green field product intent with partially realized repository foundation
- **Primary actor:** Repository maintainer

## Requirement Sources

- Current repository source foundation in `src/CodeAnalysis.CSharp/`
- Current test foundation in `tests/CodeAnalysis.CSharp.Tests/`
- Maintainer decisions captured during the requirement review interview
- `/mnt/s/Projects/roslynator/src/Common/CSharp/Analysis/StructuralHonesty/StructuralHonestySyntaxRewriter.cs` - reference only, not a source to copy verbatim

## Functional Requirements

### FR-001 | Must Have: Single package and unified analyzer contract
**Details:** The product shall ship as a single NuGet package containing one unified Roslyn analyzer and one unified Roslyn code fix provider centered on structural honesty. The MVP formatter diagnostic contract shall be `ASCA0001`.  
**Evidence:** Maintainer explicitly chose one analyzer, one code fix provider, and one diagnostic contract.

### FR-002 | Must Have: Analyzer targeting and support baseline wording
**Details:** The analyzer and code-fix implementation shall target `netstandard2.0` for standard Roslyn consumption, while formatter behavior is guaranteed only for the latest repository-supported .NET and C# baseline.  
**Evidence:** Maintainer explicitly chose `netstandard2.0` targeting with latest-version-only support guarantees.

### FR-003 | Must Have: Stable public formatter contract
**Details:** The formatter shall have a stable diagnostic ID, clear title, documented canonical output, and default severity `Warning`, with severity configurable only through standard Roslyn and `.editorconfig` mechanisms.  
**Evidence:** `FR-002` and `FR-017` were kept; maintainer retained standard severity configuration.

### FR-004 | Must Have: Shared normalization core
**Details:** The implementation shall use a shared formatting normalization core so analyzer and fixer behavior cannot diverge.  
**Evidence:** Maintainer kept the shared-core requirement unchanged.

### FR-005 | Must Have: README maintenance obligation
**Details:** `README.md` shall act as the consumer entry point for formatter philosophy, high-level scope boundaries, and the supported configuration mechanism and settings. Detailed supported syntax-family behavior and canonical formatting examples may live in `docs/specs/structural-honesty/`, while tests remain the authoritative executable contract for exact canonical output.  
**Evidence:** Maintainer chose to keep `README.md` short and use the structural-honesty spec docs for detailed examples and syntax-family documentation.

### FR-006 | Must Have: Deterministic and idempotent behavior
**Details:** The formatter shall produce deterministic output, remain idempotent after fixing, enforce one canonical multiline layout per supported construct, and preserve semantics and meaningful trivia unless explicitly documented otherwise.  
**Evidence:** Maintainer kept `FR-006` through `FR-009` unchanged.

### FR-007 | Must Have: Safety boundaries for unsupported and generated code
**Details:** Unsupported or unsafe constructs shall produce no diagnostic and remain unfixed until explicitly supported. Generated code shall be skipped by default using standard Roslyn generated-code handling, including files matching `*.generated.*` as an explicit example.  
**Evidence:** Maintainer kept the safety-boundary requirement, chose no-diagnostic behavior for unsupported cases, and clarified generated-code handling scope.

### FR-008 | Must Have: Minimal MVP configuration surface
**Details:** MVP shall support `max_line_length` with default `120`, honor `.editorconfig` `indent_style`, `indent_size`, and explicit line-ending settings, default to `space` and indent size `4` when absent, preserve inferred input line endings when `end_of_line` is absent or invalid, and exclude both preserve-input formatting mode and relaxed compatibility mode from MVP.  
**Evidence:** Maintainer kept `FR-014` through `FR-019`, then confirmed inferred line-ending preservation as the fallback behavior when no valid explicit setting exists.

### FR-009 | Must Have: Supported syntax families under `ASCA0001`
**Details:** MVP coverage shall be expressed as supported syntax families under `ASCA0001`, including line-length-driven expansion, declarations, invocation-like forms, chains, conditional and boolean expressions, string concatenation, expression-bodied members, lambdas, anonymous methods, initializers, and value-anchor layouts.  
**Evidence:** Maintainer chose to rewrite syntax-family requirements under a single unified rule.

### FR-010 | Must Have: Deferred operational features moved out of MVP
**Details:** Custom `.editorconfig` generated-header markers and custom `//ASCA disable`, `//ASCA restore`, and `//ASCA once` suppression comments shall remain future scope rather than MVP scope. Standard Roslyn suppression mechanisms remain documented and available.  
**Evidence:** Maintainer moved prior `FR-012` and `FR-013` to future enhancement scope.

### FR-011 | Must Have: TDD coverage per supported syntax family
**Details:** Every supported syntax family shall have the full applicable test matrix under `ASCA0001`, including analyzer, fixer, idempotence, trivia-preservation, nested or mixed-construct, configuration-variant, unsupported-boundary, and compilation-safety coverage where applicable, rather than coverage defined per separate rule ID.  
**Evidence:** Maintainer chose to rewrite `FR-029` through `FR-033` around syntax families under one analyzer and then required every syntax family to carry all applicable test cases.

### FR-012 | Must Have: Formatter boundary ownership
**Details:** Standard SDK and `.editorconfig` formatting shall remain responsible for basic whitespace and brace placement outside the custom structural-honesty formatter scope.  
**Evidence:** Maintainer agreed the prior assumption should be promoted to a requirement.

### FR-013 | Must Have: Canonical style priority
**Details:** For supported constructs, one canonical style shall take priority over preserving legacy local formatting choices.  
**Evidence:** Maintainer agreed the prior assumption should be promoted to a requirement.

### FR-014 | Must Have: Incremental syntax rollout under TDD
**Details:** Future syntax-form support shall be added incrementally under TDD rather than through one broad formatter rewrite.  
**Evidence:** Maintainer promoted the incremental-delivery assumption into a requirement.

### FR-015 | Must Have: Multiple statements on one physical line are split into separate lines
**Details:** When multiple supported statements, or a statement header together with its embedded statement, appear on the same physical line, the formatter shall rewrite the code so the embedded or later statement starts on its own line using the canonical indentation for its containing scope.  
**Evidence:** Maintainer explicitly requested structural-honesty handling for same-line statement sequences.

## Business Rules and Validations

### BR-001: One diagnostic contract for MVP
**Rule:** MVP formatter behavior is expressed through one unified analyzer and code fix contract, `ASCA0001`, not a catalogue of separate formatter diagnostic IDs.  
**Why it matters:** This keeps the product definition aligned with the intended implementation model.

### BR-002: Latest-version support guarantee only
**Rule:** Even though analyzer/code-fix implementation targets `netstandard2.0`, guaranteed formatter behavior is limited to the latest repository-supported .NET/C# baseline.  
**Why it matters:** This preserves analyzer-host compatibility without overpromising behavior on unsupported baselines.

### BR-003: MVP excludes selected advanced operational features
**Rule:** Custom generated-header markers and custom `//ASCA` suppression comments are explicitly excluded from MVP.  
**Why it matters:** This keeps MVP focused on core structural-honesty behavior.

### BR-004: Standard formatting owns basic whitespace outside scope
**Rule:** The custom formatter does not own all formatting behavior; standard SDK and `.editorconfig` formatting continue to own basic whitespace and brace placement outside custom scope.  
**Why it matters:** This prevents scope creep and clarifies system boundaries.

## Edge Cases and Failure Modes

### EC-001: Unsupported construct encountered
**Scenario:** A syntax form is not yet in the supported syntax-family list or cannot be safely normalized.  
**Expected behaviour:** The formatter emits no diagnostic and does not rewrite it automatically until explicit support is implemented.

### EC-002: Generated file encountered
**Scenario:** A file is recognized as generated code under standard Roslyn generated-code handling, including files matching `*.generated.*`.  
**Expected behaviour:** The analyzer and fixer skip the file by default.

### EC-003: Already multiline but malformed layout
**Scenario:** A supported construct is already multiline but does not match the canonical shape.  
**Expected behaviour:** The formatter rewrites it into the documented structural-honesty layout if safe.

### EC-004: Existing formatting differs from canonical style
**Scenario:** Legacy source uses a local convention that differs from the canonical multiline style.  
**Expected behaviour:** The formatter normalizes it to the canonical style instead of preserving the input shape.

## Data, State, and Integrations

### Data Changes
- The product publishes one formatter diagnostic contract, `ASCA0001`, with documented syntax-family coverage.
- The product consumes syntax-tree structure, trivia, and analyzer-config inputs during analysis and fixing.
- No persistent runtime database or external state is introduced by this product.

### Integration 1: Roslyn compiler platform
**Direction:** Bidirectional  
**Protocol:** Roslyn APIs  
**Purpose:** Parse syntax trees, report diagnostics, and apply code fixes.  
**Impact:** The product must remain compatible with standard analyzer and code-fix hosting.

### Integration 2: `.editorconfig`
**Direction:** Inbound  
**Protocol:** Analyzer config options  
**Purpose:** Provide width, indentation, line-ending, and severity-related inputs.  
**Impact:** The product must preserve the minimal supported configuration surface and fallback behavior.

### Integration 3: Standard .NET and IDE tooling
**Direction:** Outbound  
**Protocol:** NuGet, MSBuild, CLI, Roslyn IDE integration  
**Purpose:** Allow standard package consumption in IDEs, `dotnet build`, and validation workflows.  
**Impact:** The product must not require custom integration layers.

## Non-Functional and Operational Requirements

Include only requirements relevant to this task or feature.

### NFR-001 | Determinism: Stable second-pass output
**Details:** Repeated formatting output must be byte-identical after second application.  
**Target:** No text change on second application.  
**Measurement:** Idempotence tests against supported syntax families.

### NFR-002 | Semantic Safety: No new compilation errors
**Details:** Applying fixes must not introduce new compilation errors in the supported syntax-family test corpus under the unified structural-honesty rule.  
**Target:** No new compile errors after applying fixes in supported scenarios.  
**Measurement:** Analyzer and code-fix tests with post-fix compilation validation.

### NFR-003 | Trivia Preservation: Preserve comments and attachment
**Details:** Existing comments remain present and attached to the same logical construct in all relevant fixer tests.  
**Target:** All dedicated trivia-preservation tests pass.  
**Measurement:** Explicit trivia-preservation test coverage.

### NFR-004 | Performance: Fast single-document fixing
**Details:** A single-document fix for a 2,000-line document should complete quickly enough for IDE and CI usage when measured on a machine with at least 8 CPU cores, 16 GB memory, and SSD storage in Release build.  
**Target:** Under 1 second on a machine meeting those minimum hardware boundaries.  
**Measurement:** Performance-oriented test or benchmark coverage.

### NFR-005 | Compatibility: Correct targeting and support language
**Details:** The product definition must clearly distinguish analyzer/code-fix target framework compatibility from supported formatter behavior guarantees.  
**Target:** `netstandard2.0` targeting for analyzer hosting and latest repository-supported .NET/C# behavior guarantee.  
**Measurement:** Consistent wording across product documentation.

### NFR-006 | Operability: Standard tooling consumption
**Details:** The package must remain consumable through standard .NET and Roslyn tooling without any custom integration layer.  
**Target:** Works with standard NuGet, IDE, and build workflows.  
**Measurement:** Product design remains compatible with standard analyzer consumption.

### NFR-007 | Dependency Footprint: No new third-party runtime dependencies
**Details:** No new third-party runtime dependency is introduced without explicit approval.  
**Target:** Zero new unapproved third-party runtime dependencies.  
**Measurement:** Project and package review during implementation.

### NFR-008 | Testability: Full syntax-family coverage model
**Details:** Coverage obligations must be expressed against supported syntax families under `ASCA0001`, not against a removed multi-rule formatter catalogue. Every supported syntax family shall have the full applicable test matrix, including analyzer, fixer, idempotence, trivia-preservation, nested or mixed-construct, configuration-variant, unsupported-boundary, and compilation-safety coverage where applicable.  
**Target:** 100% of MVP syntax families covered by the full applicable test matrix.  
**Measurement:** Test inventory mapped to supported syntax families.

## Acceptance Criteria

Write acceptance criteria as observable outcomes.

1. The product definition clearly states that MVP uses one unified analyzer and one unified code fix provider under `ASCA0001`.
2. The product definition clearly states that analyzer/code-fix implementation targets `netstandard2.0`, while supported formatter behavior is guaranteed only for the latest repository-supported .NET/C# baseline.
3. The product definition lists the approved MVP syntax families in a way concrete enough to drive implementation and tests, and does not describe them as separate formatter diagnostic IDs.
4. The product definition places custom generated-header markers and custom `//ASCA` suppression comments in future scope rather than MVP scope.
5. The product definition states that standard SDK and `.editorconfig` formatting own basic whitespace and brace placement outside custom formatter scope.
6. The product definition states that canonical output takes priority over preserving legacy local layouts.
7. The product definition expresses a full applicable test matrix for each supported syntax family under the unified structural-honesty model.
8. The product definition states that unsupported or unsafe constructs emit no diagnostic and remain unfixed until explicit support is added.
9. The product definition requires `README.md` to document formatter philosophy, high-level scope boundaries, configuration, and supported settings, and to point readers to the structural-honesty specs for detailed syntax-family behavior and formatting examples, while tests remain the authoritative executable contract for exact canonical output.
10. The product definition states that multiple supported statements on the same physical line are rewritten so the later statement starts on a new line with canonical indentation for its scope.

## Assumptions

### A-001: Existing structural-honesty tests remain discovery input unless explicitly adopted into the baseline
**Details:** The current structural-honesty tests are treated as discovery input unless a specific behaviour is explicitly accepted into this requirements baseline through current documentation or review decisions. Where exact canonical output is documented in examples, tests remain the authoritative executable contract.  
**Impact if wrong:** If discovery-only tests are later treated as authoritative without explicit adoption, or if explicitly accepted baseline behaviour is ignored, the approved requirements may conflict with accepted implementation expectations.

## Open Questions and Owners

### Q-001: Future enhancement prioritization after MVP
**Question:** Which future enhancement should form phase 2 after MVP: custom generated-header markers, custom `//ASCA` suppression comments, directives and documentation-trivia handling, leading-`=>` layouts, or broader string and interpolation heuristics?  
**Owner:** Product owner  
**Why it matters:** It affects the post-MVP roadmap and the order of future design and test work.

# Requirements: Opinionated C# Formatting Analyzer and Code Fix Package

> **Status:** Draft  
> **Date:** 2026-03-08  
> **Prepared by:** Repository maintainer with help of OpenCode (`github-copilot/gpt-5.4`)  
> **Audience:** Solution Architects, Technical Leads, Engineering Managers

---

## 1. Executive Summary

This project defines an opinionated C# formatting product delivered as a single NuGet package containing Roslyn analyzers and code fixers. The package must enforce a deterministic, minimal-option formatting style derived from the existing repository specification, the structural-honesty test corpus, and Prettier's option philosophy.

The result must be ready for solution architecture and TDD-based implementation planning. The package is intended to stop formatting debates, provide predictable diagnostics and fixes in IDE and CI workflows, and preserve code semantics and trivia while normalizing supported syntax into a single canonical layout.

### Source Inputs

- `docs/csharp-formatting-specification.md`
- `docs/tests/RCS1271FixStructuralHonestyTests.cs`
- Prettier option philosophy: https://prettier.io/docs/option-philosophy

---

## 2. Problem Statement

The repository already contains a style manifesto and a rich set of exploratory structural-formatting tests, but they do not yet form a single deterministic implementation contract.

Current gaps:

- some rules are defined as style guidance but not as syntax-driven formatter behavior
- some test cases preserve multiple acceptable shapes instead of choosing one canonical output
- several edge cases are visible in tests, but not promoted into explicit product requirements
- the future implementation target is a single NuGet package, so rules must be precise enough for analyzer diagnostics, safe code fixes, and TDD acceptance criteria

Without a clarified requirements document, the architect cannot confidently choose the formatter architecture, rule boundaries, or rollout plan.

---

## 3. Goals & Success Criteria

| Goal | Measurable Success Criterion |
|------|------------------------------|
| Deliver a single distributable product | One NuGet package ships analyzers and code fixers for all MVP rules |
| Eliminate formatting ambiguity | Each supported syntax form has exactly one canonical multiline layout |
| Keep configuration minimal | MVP exposes at most three formatting options: max line length, indent style, indent size |
| Be safe for automated fixes | Applying the same fix twice produces byte-identical output and preserves compilation behavior |
| Support TDD implementation | Every MVP rule has positive, negative, fix, trivia-preservation, and idempotence tests |
| Fit standard .NET workflows | Diagnostics and fixes work in IDE, `dotnet build`, `dotnet format` and test pipelines |

---

## 4. Stakeholders

| Role | Name / Team | Responsibility |
|------|-------------|----------------|
| Product Owner | Repository maintainer | Prioritization, acceptance, scope decisions |
| Solution Architect | Assigned architect / technical lead | Architecture, implementation plan, rollout |
| End Users | C# developers consuming the NuGet package | Author and maintain formatted code |
| CI / Tooling Owners | Repository and pipeline maintainers | Build integration, package adoption, validation |

---

## 5. User Roles & Personas

### C# Developer
- **Who they are:** A developer writing or reviewing C# code in IDE and CI workflows.
- **Goals:** Receive clear diagnostics, apply safe fixes, and avoid style debates.
- **Key actions:** Write code, trigger code fixes, run builds/tests, review diffs.

### Repository Maintainer
- **Who they are:** The maintainer defining the house style for this package and downstream consumers.
- **Goals:** Publish a stable, opinionated formatter with minimal configuration burden.
- **Key actions:** Approve rules, review edge cases, version the package, monitor adoption.

### Solution Architect
- **Who they are:** The engineer designing the implementation and TDD rollout.
- **Goals:** Convert this requirements set into a technical design, phased delivery plan, and validation strategy.
- **Key actions:** Define architecture, testing strategy, package boundaries, and migration path.

---

## 6. Functional Requirements

### 6.1 Product Shape

| ID | Requirement | Priority | Notes |
|----|-------------|----------|-------|
| FR-001 | The solution shall produce a single NuGet package containing Roslyn analyzers and Roslyn code fixers for C# formatting rules. | Must Have | Final product shape |
| FR-002 | Each supported formatting rule shall have a stable diagnostic ID, clear title, documented canonical output, and default diagnostic severity `Warning`. | Must Have | Enables IDE and CI usage |
| FR-003 | Each auto-fixable rule shall provide a `CodeFixProvider`; document-wide or solution-wide fixes shall be available through Roslyn `FixAll` where safe. | Must Have | Required for practical adoption |
| FR-004 | The implementation shall use a shared formatting normalization core so analyzer and fixer behavior cannot diverge rule-by-rule. | Must Have | Architecturally preferred |
| FR-005 | The repository shall keep `README.md` up to date with project philosophy, the minimal supported settings/configuration surface, and a section near the bottom that lists currently supported rules, their descriptions, options/configuration, and other important evolving notes for consumers. | Must Have | Public repository readiness |

### 6.2 Formatting Model

| ID | Requirement | Priority | Notes |
|----|-------------|----------|-------|
| FR-006 | The formatter shall be deterministic: the same syntax tree and options shall always produce the same output. | Must Have | Core product guarantee |
| FR-007 | The formatter shall be idempotent: formatting already formatted code shall produce no text changes. | Must Have | Required for stable diffs |
| FR-008 | Supported constructs shall have exactly one canonical multiline layout; the formatter shall not preserve alternative input layouts merely because they are already present. | Must Have | Prettier-like philosophy |
| FR-009 | The implementation shall preserve program semantics, comments, disabled text, and meaningful trivia unless a documented rule explicitly relocates whitespace around them. | Must Have | Safety requirement |
| FR-010 | Unsupported or unsafe constructs shall not be rewritten automatically; they may produce analyzer diagnostics only, or no diagnostic, until support is implemented. | Must Have | Safety over reach |
| FR-011 | Generated code shall be excluded from diagnostics and automatic fixes by default. Files matching `*.generated.*` shall always be treated as generated for analyzer/fixer skip purposes. | Must Have | Standard analyzer behavior |
| FR-012 | MVP shall support a custom `.editorconfig` setting that defines auto-generated header markers; files whose headers match those markers shall be skipped by formatter analyzers and code fixes. The default value shall include the most common auto-generated markers. | Must Have | Custom generated-file skip support |
| FR-013 | MVP shall support source-level suppression through `//ASCA disable <rule-id>`, `//ASCA restore <rule-id>`, and `//ASCA once <rule-id>` comments for formatter/analyzer rules, while also documenting standard Roslyn suppression mechanisms such as `#pragma warning disable/restore` and `[SuppressMessage]`. | Must Have | Scoped suppression support |

### 6.3 Configuration Philosophy

| ID | Requirement | Priority | Notes |
|----|-------------|----------|-------|
| FR-014 | MVP shall support `max_line_length` with default `120` as the primary formatter-specific width setting. | Must Have | Minimal option surface |
| FR-015 | MVP shall honor `.editorconfig` `indent_style` and `indent_size` when producing indentation in diagnostics and fixes. When `indent_style` is not configured, spaces shall be the default. When `indent_size` is not configured, `4` shall be the default. | Must Have | Standard indentation integration |
| FR-016 | MVP shall honor `.editorconfig` linebreak style settings such as `end_of_line` when producing fixed output. When `end_of_line` is not configured, the formatter shall infer the linebreak style from the file, using the majority line style in the formatted block as the winner. | Must Have | Standard line-ending integration |
| FR-017 | Diagnostic severities shall be configurable through standard Roslyn and `.editorconfig` mechanisms, but severity is not a formatting-style option. All rules shall default to `Warning` unless explicitly documented otherwise. | Must Have | Standard tooling integration |
| FR-018 | A formatter mode that preserves existing line breaks or token placement shall not be provided in MVP. | Must Have | Avoid hidden options |
| FR-019 | A future `relaxed` compatibility mode shall be treated as out of scope unless migration pain proves that it is technically necessary. | Won't Have | Explicitly excluded from MVP |

### 6.4 Rule Coverage - MVP

| ID | Requirement | Priority | Notes |
|----|-------------|----------|-------|
| FR-020 | The package shall implement line-length enforcement and canonical line breaking for supported constructs. | Must Have | `ASCA0001` |
| FR-021 | The package shall implement canonical multiline formatting for method, constructor, indexer, and delegate declarations. | Must Have | `ASCA0002` |
| FR-022 | The package shall implement canonical multiline formatting for invocation-like syntax, including method calls, object creation argument lists, attributes and attribute arguments, anonymous object arguments, and constructor initializer arguments. | Must Have | `ASCA0003` plus MVP syntax expansion |
| FR-023 | The package shall implement canonical formatting for multiline method chains with leading-dot continuation style. | Must Have | `ASCA0004` |
| FR-024 | The package shall implement canonical formatting for multiline conditional and boolean expressions with leading operators across `if`, `while`, `for`, `foreach`, `using`, `lock`, `switch`, parenthesized binary expressions, ternary expressions, and switch expressions where the same structural rules apply. | Must Have | `ASCA0005`, `ASCA0006` plus MVP syntax expansion |
| FR-025 | The package shall implement canonical formatting for multiline string concatenation using leading `+` continuation style, and shall safely support interpolated multiline and verbatim strings without rewriting string content semantics. | Must Have | `ASCA0007` plus string-form support |
| FR-026 | The package shall implement canonical formatting for expression-bodied members, lambda expressions, and anonymous methods using `delegate`. | Must Have | `ASCA0008`, `ASCA0009` plus MVP syntax expansion |
| FR-027 | The package shall implement canonical formatting for multiline object and collection initializers, including nested object initializers, anonymous object creation, record construction, `with` expressions, tuples, arrays, and collection expressions. | Must Have | `ASCA0010` plus MVP syntax expansion |
| FR-028 | The package shall implement canonical formatting for multiline equals-value, assignment, and return-expression value layouts so the value expression starts on the next line under its owning syntax anchor and nested child constructs expand honestly. | Must Have | Expanded structural-honesty requirement |

### 6.5 Validation and TDD

| ID | Requirement | Priority | Notes |
|----|-------------|----------|-------|
| FR-029 | Each MVP rule shall have analyzer tests for compliant code and non-compliant code. | Must Have | Baseline TDD requirement |
| FR-030 | Each MVP rule shall have fixer tests covering normal cases, comment-preservation cases, malformed-layout normalization cases, and suppression-boundary cases where applicable, including `//ASCA disable/restore/once` forms. | Must Have | Required by current test corpus |
| FR-031 | Each MVP rule shall have at least one idempotence test that proves formatting an already fixed document makes no further changes. | Must Have | Stability guarantee |
| FR-032 | The indentation, linebreak, generated-header skip, and suppression integration shall have dedicated tests for default-space indentation when `indent_style` is absent, default `indent_size = 4` when absent, non-default `indent_size`, supported line-ending styles, `end_of_line` fallback behavior based on majority line style in the formatted block, default common auto-generated markers, custom auto-generated header marker matching, and `//ASCA disable/restore/once` suppression behavior. | Must Have | Ensures `.editorconfig` and suppression support are real |
| FR-033 | Expanded MVP syntax forms shall have dedicated tests for nested structures, mixed constructs, and trivia preservation. | Must Have | Prevents shallow MVP support |
| FR-034 | Unsupported future-scope constructs shall be tracked by pending or skipped tests rather than silent assumptions. | Should Have | Makes roadmap explicit |

---

## 7. Non-Functional Requirements

| Category | Requirement | Target |
|----------|-------------|--------|
| Determinism | Repeated formatting output | Byte-identical after second application |
| Semantic Safety | Build behavior after fix | No new compilation errors in rule-specific test corpus |
| Trivia Preservation | Comments and trivia | Existing comments remain present and attached to the same logical construct in all fixer tests |
| Performance | Single document fix latency | Complete fix for a 2,000-line document in under 1 second on a standard developer machine in Release build |
| Compatibility | Supported language baseline | Target only the latest C# language version configured by the repository (`LangVersion=latest` on `net10.0`); new formatter improvements are planned only for that latest version |
| Testability | Rule coverage | 100% of MVP rules covered by positive, negative, fix, and idempotence tests |
| Operability | Standard analyzer consumption | The package is consumable by standard .NET/Roslyn tooling without any custom integration layer |

---

## 8. Data Requirements

### Core Entities

| Entity | Description | Key Attributes |
|--------|-------------|----------------|
| Formatting Rule | A documented formatting requirement mapped to an analyzer and fixer behavior. | Diagnostic ID, title, severity, syntax scope, canonical shape |
| Syntax Trigger | The syntax condition that activates a formatting rule. | Syntax kinds, width test, parent context, exclusions |
| Diagnostic | Analyzer output for a rule violation. | ID, location, message, severity |
| Code Fix | Automated text transformation for a diagnostic. | Equivalence key, scope, safety constraints |
| Rewrite Shape | Canonical syntax layout to be produced by the fixer. | Indentation, line breaks, token placement |
| Test Case | Executable proof of formatter behavior. | Input source, expected output, scenario type, trivia coverage |

### Data Flows

Source code enters through Roslyn syntax trees and semantic models where required. The analyzer identifies a syntax trigger, emits a diagnostic, and the code fix rewrites the relevant node or document into the canonical shape. Test data acts as the executable requirements corpus for all supported constructs.

---

## 9. Integrations

| System | Direction | Protocol | Purpose |
|--------|-----------|----------|---------|
| Roslyn compiler platform | Inbound / Outbound | Roslyn APIs | Parse syntax trees, report diagnostics, apply code fixes |
| `.editorconfig` | Inbound | Analyzer config options | Standard severity plus `indent_style`, `indent_size`, linebreak style settings with fallback inference, and custom auto-generated header markers |
| IDEs supporting Roslyn analyzers | Outbound | NuGet + Roslyn | Standard analyzer/code-fix discovery when the IDE already supports .NET and Roslyn |
| `dotnet build` / test pipelines | Outbound | MSBuild / CLI | Standard analyzer execution when the consumer includes the package; no custom integration required |
| NuGet package consumers | Outbound | NuGet | Package distribution and adoption |

---

## 10. Technical Constraints

- **Cloud / Hosting:** Not applicable; this is a library package.
- **Technology Stack:** C#, Roslyn analyzers/code fixers, existing repository SDK and package management conventions.
- **Deployment Model:** NuGet package consumed by IDE and build pipelines.
- **Existing Infrastructure:** Use current repository settings: `net10.0`, `LangVersion=latest`, nullable enabled, central package management. The product targets the latest C# version only; backward formatter feature coverage for older language versions is not planned.
- **Generated-file detection:** In addition to standard generated-code detection, MVP must always treat `*.generated.*` files as generated, and must support custom auto-generated header markers configured through `.editorconfig`, with a default marker list covering the most common auto-generated headers.
- **Scoped suppression:** MVP must support `//ASCA disable <rule-id>`, `//ASCA restore <rule-id>`, and `//ASCA once <rule-id>` comments for source-level suppression. Standard Roslyn suppression paths such as `#pragma warning disable/restore <rule-id>` and `[SuppressMessage]` remain available and must be documented for consumers.
- **Budget Constraints:** No new third-party runtime dependency should be introduced without explicit approval.
- **Implementation Style:** Prefer small, shared formatting primitives over many unrelated ad hoc rewriters.
- **Testing Style:** TDD is mandatory for rule delivery.

---

## 11. Scope

### In Scope

- A single NuGet package containing analyzers and code fixers.
- Deterministic canonical formatting for the MVP rule set in Appendix A.
- Explicit rule triggers, exclusions, examples, and edge-case notes.
- Comment-aware and trivia-aware fixes for supported constructs.
- TDD-first implementation for each supported rule.
- Standard Roslyn analyzer consumption through existing .NET and IDE tooling.
- Ongoing maintenance of `README.md`, including project philosophy, minimal supported settings, and a section near the bottom that documents supported rules, descriptions, options/configuration, and other important evolving notes.

### Out of Scope

- A configurable style matrix with multiple competing layout options beyond `max_line_length`, standard indentation settings, and linebreak style settings.
- A mode that preserves existing line breaks as an input-sensitive style preference.
- Rewriting generated code by default, including `*.generated.*` files and files matched by configured auto-generated header markers.
- Custom integration work for IDE suppression UX; source-level suppression relies on standard Roslyn mechanisms plus `//ASCA` comments.
- NuGet package signing; the final package is planned to be certificate-signed, but that delivery work is outside MVP.
- GitHub Actions setup for building and publishing the package to NuGet; this is the final post-MVP delivery step, not part of MVP itself.
- Contribution workflow setup for accepting the .NET open-source license agreement; this is a later future step, not part of MVP.
- Unsupported future-scope constructs listed in Section 14 until dedicated rules and tests are added.
- Non-C# languages.

---

## 12. Milestones

| Milestone | Description |
|-----------|-------------|
| M1 | Approve requirements baseline and rule inventory |
| M2 | Produce technical specification and TDD rollout plan |
| M3 | Implement shared formatting core and first vertical slice |
| M4 | Deliver MVP rule set with tests and package output |
| M5 | Complete the final post-MVP delivery step: set up GitHub Actions to build and publish the package to NuGet |
| M6 | Evaluate phase-2 rules and later delivery steps such as certificate signing and contributor workflow setup |

---

## 13. Assumptions

- Standard `.editorconfig` whitespace and brace settings continue to handle basic formatting that does not require custom analyzers.
- A single canonical style is more important than preserving legacy local formatting choices.
- The current structural-honesty tests are treated as discovery input, not as the final canonical output contract where they preserve multiple shapes.
- The architect may choose a shared document-rewriter core even though delivery is still analyzer and code-fix based.
- Future-scope syntax forms will be added incrementally under TDD rather than solved in a single formatter rewrite.

---

## 14. Open Questions

| # | Question | Owner | Due |
|---|----------|-------|-----|
| 1 | Which remaining future-scope constructs should form phase 2 after the expanded MVP: directives/doc trivia handling, leading-`=>`, leading-`=`, or broader interpolation layout rules? | Product owner | Before M5 |

---

## 15. Risks

| Risk | Likelihood | Impact | Mitigation |
|------|-----------|--------|------------|
| Rule interactions create conflicting fixes | Medium | High | Use a shared normalization core and idempotence tests |
| Comment or trivia movement changes readability or semantics | Medium | High | Add dedicated trivia-preservation tests before broadening scope |
| Future blank-line grouping support may create noisy diffs or subjective grouping decisions | Medium | Medium | Keep `ASCA9999` out of MVP and only introduce it later with a narrow syntax-driven rule contract and dedicated fixer tests |
| Too many options reintroduce style debates | Medium | High | Freeze MVP option surface to `max_line_length` plus standard indentation and linebreak settings only |
| Package publishing is blocked later by missing signing preparation | Medium | Medium | Record certificate-based NuGet signing as a post-MVP delivery requirement in the architecture plan |
| Open-source contribution onboarding is delayed by missing contributor agreement flow | Medium | Medium | Record .NET open-source license agreement workflow setup as a later future step |

---

## Appendix A - Canonical Formatting Rule Catalogue

### A.1 Global Application Policy

- Apply custom rules only to non-generated `.cs` files.
- Treat `*.generated.*` files as generated for analyzer/fixer skip purposes.
- Treat files with configured auto-generated header markers as generated for analyzer/fixer skip purposes.
- Respect supported single-line disable/enable comments that suppress analyzer/fixer processing for a multiline region.
- Do not rewrite inside disabled preprocessor regions, malformed syntax trees, or constructs where trivia cannot be preserved safely.
- Raw strings, documentation comments, and directive trivia are outside MVP unless a rule explicitly supports them.
- Standard SDK and `.editorconfig` formatting remains responsible for simple whitespace and brace placement not covered here.
- The formatter follows one structural principle across all rules: once a construct becomes multiline, nested child constructs must either stay truly single-line or expand into their own canonical multiline form. Half-broken layouts are invalid.

### A.2 Minimal Options

- `max_line_length`: integer, default `120`
- `.editorconfig` `indent_style`: supported in MVP
- if `indent_style` is absent, `space` is used by default
- `.editorconfig` `indent_size`: supported in MVP
- if `indent_size` is absent, `4` is used by default
- `.editorconfig` linebreak style settings such as `end_of_line`: supported in MVP
- if `end_of_line` is absent, linebreak style is inferred from the file by majority line style within the formatted block
- custom `.editorconfig` auto-generated header markers: supported in MVP for analyzer/fixer skipping
- default auto-generated header markers: included for the most common generated-file headers
- `*.generated.*` files: always skipped as generated code
- `//ASCA disable <rule-id>`, `//ASCA restore <rule-id>`, and `//ASCA once <rule-id>`: supported in MVP
- standard Roslyn suppression mechanisms such as `#pragma warning disable/restore` and `[SuppressMessage]`: documented and supported through analyzer diagnostics
- No formatter-specific options beyond `max_line_length`, standard indentation/linebreak settings, generated-file skip markers, and scoped suppression support in MVP
- No relaxed mode
- No preserve-input-line-breaks mode
- Severity remains standard Roslyn configuration, not a style option

### A.3 Rule Priority

When more than one rule could apply, use this order:

1. Preserve semantics and trivia.
2. Apply syntax-specific canonical layout for the innermost offending construct.
3. Re-evaluate the parent construct and expand outward only if width or structure still violates the spec.
4. Stop once the document is in a stable, idempotent state.

### ASCA0001 - Line length limit

- **Description:** A formatted line must not exceed `max_line_length`, default `120`, when a supported syntax-specific rewrite can shorten it.
- **Apply when:** A supported construct exceeds the configured width.
- **Do not apply when:** The line is long only because of raw strings, comments, directives, or unsupported syntax that cannot be safely reflowed.
- **Rationale:** Prevents horizontal scanning and drives consistent multiline expansion.
- **Compliant:**

```csharp
var result = Compute(first, second);
```

- **Non-compliant:**

```csharp
var result = VeryLongMethodName(firstArgument, secondArgument, thirdArgument, fourthArgument, fifthArgument);
```

- **Edge cases / exceptions:** Width checking must use the post-format token layout, not raw source trivia. This rule delegates actual rewriting to construct-specific rules.
- **Options:** `max_line_length`, `indent_style`, `indent_size`, linebreak style settings such as `end_of_line`.

### ASCA0002 - Multiline declaration layout

- **Description:** Long method, constructor, indexer, local-function, and delegate declarations use one parameter per line with the closing `)` on its own line.
- **Apply when:** The full declaration header does not fit on one line.
- **Do not apply when:** The entire declaration header fits on one line.
- **Rationale:** Keeps parameter scanning stable and avoids horizontal alignment hacks.
- **Compliant:**

```csharp
public ResultType Compute(
    FirstType first,
    SecondType second,
    ThirdType third
)
{
}
```

- **Non-compliant:**

```csharp
public ResultType Compute(FirstType first,
    SecondType second, ThirdType third)
{
}
```

- **Edge cases / exceptions:** Attributes attached to parameters stay with their parameter. Generic constraints are out of MVP unless a dedicated test proves the exact layout.
- **Options:** None.

### ASCA0003 - Multiline invocation layout

- **Description:** Long invocation-like syntax uses one argument per line with the opening `(` attached to the callee and the closing `)` on its own line.
- **Apply when:** An invocation, object creation argument list, attribute argument list, or constructor initializer argument list does not fit on one line.
- **Do not apply when:** The entire invocation-like construct fits on one line.
- **Rationale:** Makes call sites visually scannable and consistent.
- **Compliant:**

```csharp
var result = LongMethod(
    first,
    second,
    third
);
```

- **Non-compliant:**

```csharp
var result = LongMethod(first,
    second,
    third);
```

- **Edge cases / exceptions:** Named arguments keep names on the same line as their value expression when that pair fits. Comments inside argument lists must be preserved and reindented.
- **Options:** None.

### ASCA0004 - Multiline chain layout

- **Description:** A multiline member-access or invocation chain uses leading-dot continuation lines, each indented one level from the receiver.
- **Apply when:** A chain spans multiple lines.
- **Do not apply when:** The entire chain fits on one line.
- **Rationale:** The leading dot makes the next operation visible first and keeps chain segments aligned.
- **Compliant:**

```csharp
return items
    .Where(x => x.IsActive)
    .OrderBy(x => x.Name)
    .ToList();
```

- **Non-compliant:**

```csharp
return items.Where(x => x.IsActive)
    .OrderBy(x => x.Name)
    .ToList();
```

- **Edge cases / exceptions:** The same leading-token rule applies to `?.` continuations. Null-forgiving `!` stays attached to the preceding expression segment.
- **Options:** None.

### ASCA0005 - Multiline condition layout

- **Description:** Long `if`, `else if`, `while`, and `do-while` conditions expand so each clause starts on its own line with leading boolean operators.
- **Apply when:** The full condition does not fit on the control-statement header line.
- **Do not apply when:** The entire condition fits on one line.
- **Rationale:** Keeps logical clauses visually separated and operators easy to scan.
- **Compliant:**

```csharp
if (
    firstCondition
    && secondCondition
    && thirdCondition
)
{
}
```

- **Non-compliant:**

```csharp
if (
    firstCondition &&
    secondCondition &&
    thirdCondition)
{
}
```

- **Edge cases / exceptions:** Nested grouped clauses follow the same rule recursively. Pattern combinators are future scope unless explicitly added.
- **Options:** None.

### ASCA0006 - Multiline boolean expression layout

- **Description:** Multiline boolean expressions outside control headers also use leading `&&` and `||` continuation style.
- **Apply when:** A boolean expression outside an `if`-style header spans multiple lines.
- **Do not apply when:** The expression fits on one line.
- **Rationale:** Keeps condition scanning consistent across contexts.
- **Compliant:**

```csharp
bool enabled =
    firstCondition
    && secondCondition
    && thirdCondition;
```

- **Non-compliant:**

```csharp
bool enabled =
    firstCondition &&
    secondCondition &&
    thirdCondition;
```

- **Edge cases / exceptions:** This rule covers assignments, variable initializers, returns, and arguments when the expression kind is boolean.
- **Options:** None.

### ASCA0007 - Multiline string concatenation layout

- **Description:** Multiline string concatenation uses leading `+` continuation lines and keeps the statement terminator on the final expression line.
- **Apply when:** A string concatenation with `+` spans multiple lines.
- **Do not apply when:** The entire concatenation fits on one line.
- **Rationale:** Keeps operators visually aligned and avoids dangling operators.
- **Compliant:**

```csharp
string text =
    first
    + second
    + third;
```

- **Non-compliant:**

```csharp
string text =
    first +
    second +
    third;
```

- **Edge cases / exceptions:** Interpolated raw strings and verbatim multiline strings are future scope.
- **Options:** None.

### ASCA0008 - Expression-bodied member layout

- **Description:** In multiline expression-bodied members, `=>` stays on the declaration line and the expression body starts on the next line, indented one level.
- **Apply when:** An expression-bodied member does not fit on one line.
- **Do not apply when:** The entire member fits on one line.
- **Rationale:** Preserves a consistent visual split between declaration and body.
- **Compliant:**

```csharp
public IEnumerable<T> Sort(IEnumerable<T> items) =>
    items
        .OrderBy(x => x.Name)
        .ThenBy(x => x.Id);
```

- **Non-compliant:**

```csharp
public IEnumerable<T> Sort(IEnumerable<T> items)
    => items.OrderBy(x => x.Name).ThenBy(x => x.Id);
```

- **Edge cases / exceptions:** The formatter shall canonicalize `=>` back onto the declaration line even if input tests previously tolerated arrow-on-next-line forms.
- **Future improvement note:** Some future-phase constructs may require a leading-`=>` layout instead of the MVP trailing-`=>` rule. Those cases are explicitly out of MVP and must only be introduced with a dedicated rule contract, examples, and test suite.
- **Options:** None.

### ASCA0009 - Lambda expression layout

- **Description:** Multiline lambdas keep parameters and `=>` together; expression bodies start on the same line if short, otherwise on the next line; statement bodies place `{` on the next line.
- **Apply when:** A lambda appears in assignment, invocation, object initialization, or chaining context and the lambda or its containing construct becomes multiline.
- **Do not apply when:** The lambda fits naturally on one line.
- **Rationale:** Treats the parameter list and arrow as one logical unit and keeps body shape explicit.
- **Compliant:**

```csharp
Func<int, int> projector =
    x =>
        x + 1;
```

```csharp
items.Where(
    x =>
    {
        return x.IsActive;
    }
);
```

- **Non-compliant:**

```csharp
Func<int, int> projector =
    x
        => x + 1;
```

```csharp
items.Where(x => {
    return x.IsActive;
});
```

- **Edge cases / exceptions:** `async` stays on the same line as the parameter list. Comments attached to the arrow or first body token must be preserved. Multiline lambda parameter lists are future scope until dedicated tests exist.
- **Future improvement note:** Some future-phase lambda scenarios may require leading-`=>` placement. MVP does not support that variant and continues to treat trailing `=>` as canonical.
- **Options:** None.

### ASCA0010 - Multiline initializer layout

- **Description:** Long object and collection initializers use Allman braces and one member or element per line.
- **Apply when:** The initializer does not fit on one line.
- **Do not apply when:** The initializer fits on one line.
- **Rationale:** Makes each assigned member or element easy to scan and diff.
- **Compliant:**

```csharp
var config = new Options
{
    Enabled = true,
    Timeout = TimeSpan.FromSeconds(30),
};
```

- **Non-compliant:**

```csharp
var config = new Options { Enabled = true, Timeout = TimeSpan.FromSeconds(30), Extra = true };
```

- **Edge cases / exceptions:** Existing trailing commas must be preserved, but analyzers and fixers must not add or remove trailing commas. MVP also covers nested object initializers, anonymous objects, record construction, `with` expressions, tuples, arrays, and collection expressions; each must reuse the same canonical multiline expansion strategy without introducing construct-specific style forks.
- **Options:** None.

### ASCA0011 - Multiline equals-value and assignment layout

- **Description:** When the value side of an `=` assignment, equals-value clause, or `return` expression becomes multiline, the owning syntax anchor stays on the first line and the value expression starts on the next line indented one level.
- **Apply when:** A local, field, property initializer, variable declaration, constant declaration, assignment expression, or `return` statement value does not fit on one line, or the value expression is already multiline.
- **Do not apply when:** The full assignment fits on one line.
- **Rationale:** This is the central structural-honesty rule observed in the test corpus. It creates a stable anchor for nested calls, awaits, chains, lambdas, initializers, and return values.
- **Compliant:**

```csharp
int result =
    await MyMethodAsync(
        first,
        second
    );
```

- **Non-compliant:**

```csharp
int result = await MyMethodAsync(
    first,
    second
);
```

- **Compliant:**

```csharp
return
    CreateResult(
        first,
        second
    );
```

- **Non-compliant:**

```csharp
return CreateResult(
    first,
    second
);
```

- **Edge cases / exceptions:** Comments between the syntax anchor and the value expression stay attached and are reindented. The same structural rule applies to nested object creation, tuples, ternaries, switch expressions, anonymous object creation, and `with` expressions when they are the value-side construct.
- **Future improvement note:** Some future-phase assignment scenarios may require a leading-`=` layout where `=` moves to the next line as the leading token of the value block. MVP does not support that variant and continues to keep `=` on the left-hand-side line.
- **Options:** None.

### ASCA9999 - Logical blank lines inside bodies (Future Phase)

- **Description:** Statement groups inside method-like bodies may be separated by exactly one blank line when a deterministic syntax boundary exists.
- **Apply when:** Future-phase implementation is approved and the body belongs to a supported method-like construct whose adjacent statements cross one of the approved trigger boundaries below.
- **Do not apply when:** The boundary would rely on semantic intent rather than syntax, or when directives, labels, malformed syntax, or unsafe trivia movement would make the rewrite ambiguous.
- **Rationale:** Potential future readability improvement, but intentionally excluded from MVP to avoid subjective grouping.
- **Canonical fixer behavior:**
  - remove blank lines at the start and end of the body
  - collapse multiple blank lines between statements to one blank line
  - insert exactly one blank line only at approved trigger boundaries
  - otherwise keep adjacent statements with no blank line between them
- **Trigger boundaries in MVP:**
  - between a contiguous declaration group and the first following non-declaration statement
  - before any major control-flow statement: `if`, `switch`, loop (`for`, `foreach`, `while`, `do`), `using`, `lock`, `fixed`, `try`
  - after any major control-flow statement when followed by another statement in the same body
  - before a terminal jump statement: `return`, `throw`, `break`, `continue`, `yield return`, `yield break`, when it is not the first statement in the body and the previous statement is not a label
  - between consecutive local function declarations and surrounding non-local-function statements
- **Do not insert a blank line:**
  - inside a contiguous declaration group
  - between consecutive simple expression statements or consecutive simple assignments purely because they are separate lines
  - between consecutive processing statements based on inferred intent or guessed execution phases
  - between stacked guard clauses if each `if` directly contains a terminal jump and there is no intervening non-guard statement
  - between a label and its immediately following statement
- **Compliant:**

```csharp
public Result Process(Input input)
{
    Validator validator = CreateValidator();
    Result result = Start(input);

    if (!validator.IsValid(result))
    {
        return Result.Invalid;
    }

    result = Transform(result);
    result = Save(result);

    return result;
}
```


- **Compliant:**

```csharp
public Result Process(Input input)
{
    Validator validator = CreateValidator();

    Result result = Start(input);

    result = Transform(result);

    return result;
}
```


- **Non-compliant:**

```csharp
public Result Process(Input input)
{
    Validator validator = CreateValidator();
    Result result = Start(input);
    if (!validator.IsValid(result))
    {
        return Result.Invalid;
    }
    result = Transform(result);
    result = Save(result);
    return result;
}
```

- **Non-compliant:**

```csharp
public Result Process(Input input)
{
    Validator validator = CreateValidator();


    Result result = Start(input);

    result = Transform(result);

    return result;
}
```

- **Edge cases / exceptions:**
  - comments stay attached to the nearest following or preceding statement; blank-line normalization must not reorder comments
  - guard-clause chains are treated as one group to avoid forced visual gaps after every early exit
  - nested statements are formatted within their own bodies independently of the parent body
  - if a directive trivia appears between statements, report conservatively or skip fixing that boundary
  - if implemented later, the rule must use the narrow syntax-driven model and must not infer additional phases inside ordinary processing sequences
- **Options:** None.

### MVP Syntax Expansion Notes

- **Invocation-like forms:** MVP includes attributes and attribute arguments, constructor initializers, and anonymous-object arguments under the same multiline argument-list principles used for regular invocations.
- **Initializer-like forms:** MVP includes nested object initializers, anonymous object creation, record construction, `with` expressions, tuples, arrays, and collection expressions. These constructs must share one canonical multiline expansion strategy rather than each inventing its own layout family.
- **Value-side structural honesty:** MVP extends the assignment/equals-value model to `return` expressions and other explicitly covered value anchors in the rule catalogue. The architect should model this as one reusable value-layout primitive.
- **Alternative callable forms:** MVP includes anonymous methods using `delegate` and should align them with lambda/body formatting where structurally comparable.
- **Expression families:** MVP includes ternary expressions, switch expressions, and parenthesized binary expressions in the multiline expression rules where the same leading-operator and indentation principles can be applied safely.
- **Control-flow headers:** MVP extends conditional-header support beyond `if`/`while` to `for`, `foreach`, `using`, `lock`, and `switch` headers when they contain multiline expressions.
- **String forms:** MVP includes interpolated multiline and verbatim strings, but must preserve string content semantics and avoid content-reflow transforms.
- **Repository documentation:** The public-facing `README.md` must explain the formatter philosophy, document the minimal supported settings/configuration surface including indentation defaults (`spaces`, `indent_size = 4`) and settings, linebreak settings and their fallback behavior, and generated-file skip markers, describe the built-in `*.generated.*` exclusion and the default common auto-generated markers, and contain near its bottom a maintained section listing supported rules, short descriptions, default severities, options/configuration, and other important evolving notes for the current package version.
- **Scoped suppression documentation:** `README.md` must document `//ASCA disable <rule-id>`, `//ASCA restore <rule-id>`, and `//ASCA once <rule-id>` comment syntax, and must also mention standard Roslyn suppression paths such as `#pragma warning disable/restore <rule-id>` and `[SuppressMessage]`.

---

## Appendix B - Future-Scope Syntax Inventory from Existing Tests

The following constructs remain future scope after the expanded MVP and should be treated as explicit backlog, not hidden assumptions:

- GitHub Actions workflows for package build and NuGet publishing after MVP completion
- certificate-based signing of the final NuGet package
- contribution workflow setup to accept the .NET open-source license agreement
- `ASCA9999` logical blank lines inside method-like bodies
- leading-`=>` layouts for selected future expression-bodied or lambda scenarios
- leading-`=` layouts for selected multiline assignment scenarios when assignment starts on the next line
- directives in trivia and documentation trivia
- broader interpolation-expression layout heuristics inside raw/interpolated strings when line wrapping would otherwise depend on string content semantics

Each future-scope item should only enter implementation after a dedicated rule contract and test suite are approved.

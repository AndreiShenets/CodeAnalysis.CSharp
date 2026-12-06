# Standard .NET / Roslyn Diagnostics & `ASCA0001` Compatibility Reference

> **Target platform:** .NET 10 (LTS) & .NET 11 (STS), matching `AndreiShenets.CodeAnalysis.CSharp` ([README.md](../../README.md), [Directory.Build.props](../../Directory.Build.props)).
> **Primary sources:** Official Microsoft Learn .NET 10/11 documentation and this repository's source code (cited inline and in [Section 7](#7-primary-sources)).

---

## 1. Scope & Diagnostic Families Overview

### 1.1 First-Party Microsoft / .NET / Roslyn Diagnostic Families

| Prefix | Family | Shipped With | Relevant to C# Style/Quality `.editorconfig` Alongside `ASCA0001`? |
| --- | --- | --- | --- |
| **`CS*`** | C# compiler errors & warnings (syntax, semantic, nullability `CS86xx`, warning waves) | .NET SDK (`csc` / Roslyn) | **Yes (orthogonal).** Compiler correctness & nullability. Configured via `<TreatWarningsAsErrors>`, `<WarningLevel>`, `<Nullable>`, or `dotnet_diagnostic.CSxxxx.severity`. |
| **`IDE*`** | Roslyn code-style rules (130 documented rules: language, unnecessary code, formatting `IDE0055`, naming `IDE1006`, experimental whitespace `IDE2000`–`IDE2006`) | .NET SDK (Roslyn analyzers) | **Primary overlap / complement.** `IDE0055` and `IDE2001`–`IDE2006` directly overlap/conflict with `ASCA0001`; nearly all other `IDE*` rules are complementary. |
| **`CA*`** | .NET code-quality analyzers (332 documented rules across Design, Documentation, Globalization, Interoperability, Maintainability, Naming, Performance, Reliability, Security, Usage) | .NET SDK (`Microsoft.CodeAnalysis.NetAnalyzers` built-in) | **Yes (mostly orthogonal; minor overlaps with `IDE*`).** No layout overlap with `ASCA0001`. |
| **`SYSLIB*`** | .NET runtime library obsoletions (`SYSLIB0001`+), source-generator diagnostics (`SYSLIB1xxx`), and experimental API diagnostics (`SYSLIB5xxx`) | .NET BCL / SDK | **Orthogonal.** API deprecation and source-generator diagnostics (e.g., `LoggerMessage`, `GeneratedRegex`, `LibraryImport`). |
| **`IL*` / `AOT*`** | Trimming (`IL2xxx`), single-file (`IL3000`–`IL3005`), and Native AOT (`IL3050`+) analyzers | .NET SDK (`PublishTrimmed` / `PublishSingleFile` / `PublishAot`) | **Orthogonal (deployment-specific).** Enabled when trimming/single-file/AOT properties are turned on. |
| **`RS*`** | Roslyn analyzer-authoring diagnostics (`Microsoft.CodeAnalysis.Analyzers`, e.g. `RS1xxx`, `RS2xxx` release tracking) | NuGet (`Microsoft.CodeAnalysis.Analyzers`) | **Orthogonal (analyzer projects only).** Relevant to this repo's own `src/CodeAnalysis.CSharp` project, not general consumer `.editorconfig`. |
| **`ASP*`** | ASP.NET Core MVC / Minimal API / Blazor analyzers (e.g., `ASP0xxx`, `ASPDEPR*`) | `Microsoft.NET.Sdk.Web` / ASP.NET Core | **Orthogonal (web projects only).** |
| **`ENC*`** | Edit and Continue / Hot Reload diagnostics | IDE / Roslyn | **No.** Editor-only runtime edit feedback. |
| **`JSON*` / `RE*`** | Embedded JSON (`JSON001`, `JSON002`) and Regex (`RE0001`) string diagnostics | Visual Studio IDE | **Orthogonal (IDE-only).** Surfaced only in Visual Studio. |

### 1.2 Key MSBuild, `.editorconfig`, and CLI Switches

* **`<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>`** — Required for `IDE*` rules to run during `dotnet build` (disabled on CLI builds by default; active in IDE). Note: a small set of IDE-only rules (e.g., `IDE1007`, `IDE3000`, and certain cross-file/editor-only rules in Roslyn's `EnforceOnBuildValues`) still run only in the IDE. Enabled in this repo's [Directory.Build.props](../../Directory.Build.props#L43).
* **`<AnalysisLevel>` & `<AnalysisLevel<Category>>`** — Locks analyzer rule sets to a .NET release (`8`, `9`, `10`, `11`, `latest`, `preview`), optionally compounded with a mode (`latest-recommended`, `11-all`). Applies to `CA*` and (when `EnforceCodeStyleInBuild` is `true`) `IDE*`. Takes precedence over `<AnalysisMode>`.
* **`<AnalysisMode>` & `<AnalysisMode<Category>>`** — Controls default enablement: `None`, `Default`, `Minimum`, `Recommended`, `All`. Per-category variants exist for all 12 categories: `Design`, `Documentation`, `Globalization`, `Interoperability`, `Maintainability`, `Naming`, `Performance`, `SingleFile`, `Reliability`, `Security`, `Style` (this repo sets `<AnalysisModeStyle>All</AnalysisModeStyle>` in [Directory.Build.props](../../Directory.Build.props#L42)), `Usage`.
* **`<EnableNETAnalyzers>`** — Defaults to `true` for projects targeting .NET 5+; only needed to opt in for older TFMs or opt out (`false`).
* **`<CodeAnalysisTreatWarningsAsErrors>`** — Defaults to following `<TreatWarningsAsErrors>`; set to `false` to keep `CA*` warnings non-fatal under `-warnaserror`.
* **Category severity in `.editorconfig`** — `dotnet_analyzer_diagnostic.category-<Category>.severity = <none|silent|suggestion|warning|error>` sets bulk severity for a category (e.g., `category-Style`, `category-Formatting`). Individual `dotnet_diagnostic.<ID>.severity` entries override it.
  * Starting in .NET 9, option-level severities (`option = value:warning`) are also respected at build time.
* **Curated first-party baseline:** `Microsoft.Extensions.StaticAnalysis` (NuGet, .NET 11+) bundles curated `CA*`/security/performance analyzers with `<StaticAnalysisCodeType>` profiles (`ProdLib`, `ProdExe`, `Test`, `Benchmark`, `NonProdLib`, `NonProdExe`, `General`, optionally `-Tier1`/`-Tier2`).
* **`dotnet format` CLI subcommands:**
  * `dotnet format whitespace` — Runs whitespace formatting rules (`IDE0055` / `.editorconfig` formatting options) only. **Will fight `ASCA0001`** unless `IDE0055` is disabled or whitespace formatting is skipped.
  * `dotnet format style` — Runs `IDE*` code-style analyzers/fixers (filterable via `--diagnostics` / `--exclude-diagnostics`).
  * `dotnet format analyzers` — Runs non-code-style analyzers (`CA*` and third-party analyzers, **including `ASCA0001`** since `ASCA0001` has category `Formatting`, not `Style` — see [DiagnosticRules.cs](../../src/CodeAnalysis.CSharp/Rules/DiagnosticRules.cs#L12)).
  * `dotnet format` (no subcommand) — Runs all three (`whitespace` + `style` + `analyzers`). In .NET 11+, `--framework <TFM>` scopes multi-targeted projects.

---

## 2. What `ASCA0001` Owns vs. Leaves to Standard Diagnostics

Verified directly against `src/CodeAnalysis.CSharp/`, [README.md](../../README.md), and [docs/known-behavior.md](../known-behavior.md).

### 2.1 Configuration Surface of `ASCA0001`

`ASCA0001` reads **exactly four** `.editorconfig` keys ([FormattingOptions.cs](../../src/CodeAnalysis.CSharp/Configuration/FormattingOptions.cs), [FormattingOptionsBinder.cs](../../src/CodeAnalysis.CSharp/Configuration/FormattingOptionsBinder.cs)):

| Option | Default | Behavior |
| --- | --- | --- |
| `max_line_length` | `120` | Width threshold that triggers canonical multiline layout expansion. |
| `indent_style` | `space` | `space` or `tab`. |
| `indent_size` | `4` (range `1`–`16`) | Spaces per indent level when `indent_style = space`. |
| `end_of_line` | *(infer)* | `lf`, `cr`, or `crlf` forces line endings; omitted/invalid preserves inferred input line endings. |

### 2.2 What `ASCA0001` Controls

* **Inline token spacing** across all C# syntax constructs (operators, keywords, casts, colons, commas, dots, parentheses, brackets, braces, semicolons, `using` headers, attributes, patterns, queries).
* **Indentation & baselines** for all declarations, blocks, statements, switch sections (`case` blocks indented +1 in [SwitchSectionFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/SwitchSectionFormatter.cs#L86)), labels (one indent less than current in [LabeledStatementFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/LabeledStatementFormatter.cs#L48)), continuations, multiline expressions, comments/XML doc comments (block-shifted as a unit), and raw strings.
* **Line breaks & width-driven wrapping** at `max_line_length` and structural triggers (e.g., multiline assignments placed below `=`, nested/wide ternaries chopped with leading `?`/`:` in [ConditionalExpressionFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/ConditionalExpressionFormatter.cs), wide or >3-item object/with initializers expanded in [InitializerExpressionFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/InitializerExpressionFormatter.cs#L64-L68), query clauses chopped when >2 clauses or >50 chars in [QueryExpressionFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/QueryExpressionFormatter.cs#L73-L82), embedded statements forced onto their own line in [IfStatementFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/IfStatementFormatter.cs#L96-L100)).
* **Brace placement & single-line vs. expanded blocks** — Allman braces for expanded blocks; compact single-line forms allowed only where structurally valid (e.g., empty `{ }`, fitting `public int P { get; set; }` in [AccessorListFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/AccessorListFormatter.cs#L32), fitting `new() { 1, 2 }` in [InitializerExpressionFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/InitializerExpressionFormatter.cs#L27)).
* **Blank-line rules (structural & grouping):**
  * **Enforces** blank lines around multiline statements in blocks ([BlockFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/BlockFormatter.cs#L114-L122)) and switch sections ([SwitchSectionFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/SwitchSectionFormatter.cs#L72-L75)), between different root/member groups, around class declarations, and around multiline members ([SectionLayout.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/Shared/SectionLayout.cs#L142-L156)).
  * **Removes** blank lines at structural boundaries (`Structural`, `Attached` — e.g., after `:` in ctor initializers, after `?`/`:` in conditionals, after `=>` in arrow clauses) and adjacent to `{` / `}` (`BlockStart`, `BlockEnd`, `EmptyBlock` outside `#region`/directives — [BoundaryLayout.cs](../../src/CodeAnalysis.CSharp/BoundaryLayout.cs#L312-L320)).
  * **Strips** whitespace on whitespace-only blank lines and trailing whitespace at broken code boundaries ([GapTrivia.cs](../../src/CodeAnalysis.CSharp/Formatting/Engine/GapTrivia.cs#L563-L572)).
* **Line endings** — Normalizes EOL trivia when `end_of_line` is configured ([GapTrivia.cs](../../src/CodeAnalysis.CSharp/Formatting/Engine/GapTrivia.cs#L114), [GapTrivia.cs](../../src/CodeAnalysis.CSharp/Formatting/Engine/GapTrivia.cs#L236)).

### 2.3 What `ASCA0001` Intentionally Leaves Out

* **Sorting, grouping, or removing `using` directives** — [UsingDirectiveFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/UsingDirectiveFormatter.cs) only formats whitespace/breaks inside an individual `using` directive; [SectionLayout.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/Shared/SectionLayout.cs#L146) does not require blank lines between `using`s, while [CompilationUnitFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/CompilationUnitFormatter.cs#L40) uses `BoundaryLayout.Grouped` (preserving authored blank lines between `using` groups).
* **Final newline (`insert_final_newline`)** — [BoundaryLayout.FileEnd](../../src/CodeAnalysis.CSharp/BoundaryLayout.cs#L202-L218) explicitly preserves trailing gaps and final-newline presence (never adds or removes EOF newline).
* **Collapsing multiple consecutive blank lines** — `BoundaryLayout.BetweenStatements` and `BoundaryLayout.FileEnd` preserve authored blank-line counts ([BoundaryLayout.cs](../../src/CodeAnalysis.CSharp/BoundaryLayout.cs#L315)); `EnsureBlankLines` only inserts when `breaks < 2` ([GapTrivia.cs](../../src/CodeAnalysis.CSharp/Formatting/Engine/GapTrivia.cs#L383)).
* **Charset / BOM (`charset`)** — Not inspected.
* **Trailing whitespace inside comments, string literals, or `#pragma`-frozen regions** — Untouched ([docs/known-behavior.md](../known-behavior.md#L10), [GapTrivia.cs](../../src/CodeAnalysis.CSharp/Formatting/Engine/GapTrivia.cs#L54)).
* **All semantic / AST-rewriting style rules** — Naming (`IDE1006`), brace insertion/removal (`IDE0011`), `var` vs. explicit types (`IDE0007`/`IDE0008`), modifier ordering/accessibility (`IDE0036`/`IDE0040`/`IDE0044`), expression-bodied vs. block-bodied choice (`IDE0021`–`IDE0027`, `IDE0053`, `IDE0061`), file-scoped vs. block-scoped namespaces (`IDE0160`/`IDE0161`), `using` placement (`IDE0065`), collection expressions (`IDE0300`–`IDE0306`), pattern matching, null checks, simplifications, unused code removal, and file headers (`IDE0073`).

---

## 3. Deep Dive: `IDE0055` & `.editorconfig` Whitespace/Formatting Options vs. `ASCA0001`

### 3.1 Rule-Level Verdict on `IDE0055`

> **Verdict: `IDE0055` conflicts with `ASCA0001` as a whole and should be disabled (`dotnet_diagnostic.IDE0055.severity = none`) when `ASCA0001` is active.**

Because `IDE0055` is a **single diagnostic ID** governing all 39 `.NET` + `C#` formatting options together ([IDE0055 docs](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0055)), enabling `IDE0055` runs Roslyn's built-in whitespace formatter across every construct. Even when individual options are tuned, Roslyn's formatter disagrees with `ASCA0001` on:
1. **Multiline wrapping & continuation indentation** (e.g., multiline assignments, argument/parameter lists, binary/ternary operator placement, chained calls, query alignment).
2. **Conditional compact-vs-expanded rules** (`ASCA0001` expands based on `max_line_length`, item count, and syntax width; `IDE0055` options are mostly static booleans).
3. **Specific option conflicts** — notably, this repo's own `.editorconfig` currently has `dotnet_diagnostic.IDE0055.severity = warning` AND `csharp_indent_case_contents_when_block = false` ([.editorconfig](../../.editorconfig#L335-L337)), which **directly contradicts** [SwitchSectionFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/SwitchSectionFormatter.cs#L86) (which indents `case` blocks +1).
4. **`dotnet format whitespace`** runs `IDE0055` rules; running `dotnet format` (all) alongside `ASCA0001` can oscillate between `IDE0055` and `ASCA0001`.

### 3.2 Core EditorConfig Properties (Non-`IDE0055`, Editor-Level)

| Property | Owned by `ASCA0001`? | Relation | Notes |
| --- | --- | --- | --- |
| `indent_style` | **Yes** (read) | **Shared** | Keep configured; consumed by both editors and `ASCA0001`. |
| `indent_size` | **Yes** (read) | **Shared** | Keep configured; consumed by both editors and `ASCA0001`. |
| `max_line_length` | **Yes** (read) | **Shared** | Consumed by `ASCA0001` (not enforced by `IDE0055`); editors use it for ruler guides. |
| `end_of_line` | **Yes** (read) | **Shared** | Enforced by `ASCA0001` when set (`lf`/`cr`/`crlf`) and by editors. |
| `tab_width` | No | **Complementary** | Visual tab rendering width in editors; orthogonal to `ASCA0001`. |
| `charset` | No | **Complementary** | File encoding (`utf-8` / `utf-8-bom`); not checked by `ASCA0001`. |
| `insert_final_newline` | No | **Complementary** | `ASCA0001` preserves EOF newline presence ([BoundaryLayout.cs](../../src/CodeAnalysis.CSharp/BoundaryLayout.cs#L203)); editor enforces it on save. |
| `trim_trailing_whitespace` | Partial | **Complementary (caution)** | `ASCA0001` strips trailing whitespace at broken code boundaries and blank lines, not inside comments/raw strings. Keep `false` on test files with intentional trailing-whitespace fixtures (as in [.editorconfig](../../.editorconfig#L31-L32)). |

### 3.3 `.NET` Formatting Options (Under `IDE0055`)

| Option | Default | `ASCA0001` Relation | Notes |
| --- | --- | --- | --- |
| `dotnet_sort_system_directives_first` | `true` | **Complementary (safe)** | `ASCA0001` does not reorder `using`s. Safe for IDE "Sort Usings" action even with `IDE0055 = none`. |
| `dotnet_separate_import_directive_groups` | `false` | **Complementary (safe)** | `ASCA0001` preserves authored blank lines between `using` directives ([CompilationUnitFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/CompilationUnitFormatter.cs#L40)). Safe for IDE "Sort Usings". |

### 3.4 `C#` Formatting Options (Under `IDE0055`)

| Group | Option(s) | Default | `ASCA0001` Relation | Specific Conflict / Overlap Details |
| --- | --- | --- | --- | --- |
| **New-line** | `csharp_new_line_before_open_brace` | `all` | **Conflicts** | `all` fights `ASCA0001` compact forms (`new() { 1, 2 }`, `public int P { get; set; }`, `class C { }`, `else { }`). |
| **New-line** | `csharp_new_line_before_else` / `_catch` / `_finally` | `true` | **Overlaps** | `ASCA0001` always places `else`/`catch`/`finally` on a new line ([IfStatementFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/IfStatementFormatter.cs#L107)). Redundant if `true`, conflicts if `false`. |
| **New-line** | `csharp_new_line_before_members_in_object_initializers` | `true` | **Conflicts** | `ASCA0001` keeps `<= 3` items and `<= 50` chars single-line ([InitializerExpressionFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/InitializerExpressionFormatter.cs#L64-L68)); `true` forces multiline, `false` forces single-line. |
| **New-line** | `csharp_new_line_before_members_in_anonymous_types` | `true` | **Conflicts** | Same conditional compact-vs-expanded mismatch as object initializers. |
| **New-line** | `csharp_new_line_between_query_expression_clauses` | `true` | **Conflicts** | `ASCA0001` keeps 2-clause queries `<= 50` chars inline (`from x in xs select x`, [QueryExpressionFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/QueryExpressionFormatter.cs#L73-L82)) and uses baseline/baseline+1 indentation, whereas Roslyn aligns clauses to `from`. |
| **Indent** | `csharp_indent_case_contents` | `true` | **Overlaps** | `ASCA0001` always indents `case` contents +1 ([SwitchSectionFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/SwitchSectionFormatter.cs#L56)). |
| **Indent** | `csharp_indent_switch_labels` | `true` | **Overlaps** | `ASCA0001` always indents `switch` labels +1 ([SwitchStatementFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/SwitchStatementFormatter.cs#L168-L169)). |
| **Indent** | `csharp_indent_labels` | `one_less_than_current` | **Overlaps** | `ASCA0001` places labels one less than current ([LabeledStatementFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/LabeledStatementFormatter.cs#L48)). Conflicts with `flush_left` or `no_change`. |
| **Indent** | `csharp_indent_block_contents` | `true` | **Overlaps** | `ASCA0001` always indents block contents +1 ([BlockFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/BlockFormatter.cs#L105)). |
| **Indent** | `csharp_indent_braces` | `false` | **Overlaps** | `ASCA0001` never indents braces relative to their host. |
| **Indent** | `csharp_indent_case_contents_when_block` | `true` | **Conflicts** (with current `.editorconfig = false`) | `ASCA0001` indents `case` blocks +1 ([SwitchSectionFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/SwitchSectionFormatter.cs#L86)). Repo's `.editorconfig` sets `false` (direct conflict!). |
| **Spacing** | All 22 `csharp_space_*` options (`after_cast`, `after_keywords_in_control_flow_statements`, `between_parentheses`, `before/after_colon_in_inheritance_clause`, `around_binary_operators`, `between_method_*`, `before/after_comma`, `before/after_dot`, `before/after_semicolon_in_for_statement`, `around_declaration_statements`, `before_open_square_brackets`, `between_empty_square_brackets`, `between_square_brackets`) | Standard C# defaults | **Overlaps (redundant at defaults; conflicts otherwise)** | `ASCA0001` owns all inline token spacing with fixed canonical rules matching the standard C# defaults (e.g., no space after cast in [CastExpressionFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/CastExpressionFormatter.cs#L51)). Note: repo's `.editorconfig` comment on line 363 even has a typo showing `csharp_space_between_method_call_parameter_list_parentheses = true`. |
| **Wrap** | `csharp_preserve_single_line_statements` | `true` | **Overlaps** | `ASCA0001` breaks multiple statements onto separate lines ([BlockFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/BlockFormatter.cs#L110)). |
| **Wrap** | `csharp_preserve_single_line_blocks` | `true` | **Conflicts** | `ASCA0001` expands non-empty statement blocks (`void M() { return; }`) while preserving compact empty blocks `{ }` and fitting auto-properties `{ get; set; }`. Neither `true` nor `false` matches `ASCA0001`. |

### 3.5 Experimental Blank-Line / Whitespace Rules (`IDE2000`–`IDE2006`)

| ID | Option | Default | `ASCA0001` Relation | Details |
| --- | --- | --- | --- | --- |
| `IDE2000` | `dotnet_style_allow_multiple_blank_lines_experimental` | `true` | **Complementary** | `ASCA0001` preserves multiple blank lines between statements/members and at EOF ([BoundaryLayout.cs](../../src/CodeAnalysis.CSharp/BoundaryLayout.cs#L315)). Setting `false` + enabling `IDE2000` cleanly forbids double blank lines without fighting `ASCA0001`. |
| `IDE2001` | `csharp_style_allow_embedded_statements_on_same_line_experimental` | `true` | **Overlaps** | `ASCA0001` already forces embedded statements onto their own line ([IfStatementFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/IfStatementFormatter.cs#L99)). |
| `IDE2002` | `csharp_style_allow_blank_lines_between_consecutive_braces_experimental` | `true` | **Overlaps** | `ASCA0001`'s `BlockEnd` / `BlockStart` already removes blank lines adjacent to braces ([BoundaryLayout.cs](../../src/CodeAnalysis.CSharp/BoundaryLayout.cs#L316-L318)). |
| `IDE2003` | `dotnet_style_allow_statement_immediately_after_block_experimental` | `true` | **Overlaps** | `ASCA0001` already requires a blank line around any multiline statement, including blocks ([BlockFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/BlockFormatter.cs#L114-L122)). |
| `IDE2004` | `csharp_style_allow_blank_line_after_colon_in_constructor_initializer_experimental` | `true` | **Overlaps** | `ASCA0001` uses `BoundaryLayout.Structural` on `: base/this` ([ConstructorInitializerFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/ConstructorInitializerFormatter.cs#L59)), removing blank lines. |
| `IDE2005` | `csharp_style_allow_blank_line_after_token_in_conditional_expression_experimental` | `true` | **Overlaps** | `ASCA0001` uses `BoundaryLayout.Structural` on `?` and `:` ([ConditionalExpressionFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/ConditionalExpressionFormatter.cs#L148)), removing blank lines. |
| `IDE2006` | `csharp_style_allow_blank_line_after_token_in_arrow_expression_clause_experimental` | `true` | **Overlaps** | `ASCA0001` uses `BoundaryLayout.Structural` on `=>` ([ArrowExpressionClauseFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/ArrowExpressionClauseFormatter.cs#L59)), removing blank lines. |

---

## 4. Complete Catalog of Standard Roslyn Code-Style Diagnostics (`IDE*`)

Covers all **130** documented `IDE*` rules in the .NET 10 / .NET 11 Microsoft Learn index ([Code-style rules](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/)).
* **Configured in repo `.editorconfig` (`[*.cs]`):** 113 rules.
* **Missing from repo `.editorconfig`:** **17 rules** — marked with **`Missing`** below (`IDE0043`, `IDE0140`, `IDE0221`, `IDE0360`, `IDE0370`, `IDE0380`, `IDE0390`, `IDE0391`, `IDE0410`, `IDE1007`, `IDE2000`–`IDE2006`).

**Relation Legend:**
* `Conflicts` — Actively fights `ASCA0001` output.
* `Overlaps` — Enforces layout/whitespace already handled by `ASCA0001`.
* `Complementary (layout-adjacent)` — Rewrites syntax shape (braces, namespaces, expression bodies, etc.) whose formatting `ASCA0001` then handles cleanly.
* `Complementary (orthogonal)` — Semantic/naming/dead-code rule with no layout overlap.
* `N/A` — VB-only or IDE-internal/Copilot rule.

### 4.1 Formatting & Whitespace (8 rules)

| ID | Title | Key `.editorconfig` Option(s) | `ASCA0001` Relation | Current Repo `.editorconfig` | Notes |
| --- | --- | --- | --- | --- | --- |
| `IDE0055` | Fix formatting | 39 `.NET`/`C#` formatting options (see Section 3) | **Conflicts** | `warning` | Disable (`none`) when using `ASCA0001`; current repo also sets conflicting `csharp_indent_case_contents_when_block = false`. |
| `IDE2000` | Avoid multiple blank lines | `dotnet_style_allow_multiple_blank_lines_experimental` | **Complementary (layout-adjacent)** | **`Missing`** (option set `true` on L386) | Experimental. `ASCA0001` preserves multiple blank lines between statements/EOF; safe to enable with option `false` if desired. |
| `IDE2001` | Embedded statements must be on their own line | `csharp_style_allow_embedded_statements_on_same_line_experimental` | **Overlaps** | **`Missing`** | Experimental; superseded by `ASCA0001`. |
| `IDE2002` | Consecutive braces must not have blank line between them | `csharp_style_allow_blank_lines_between_consecutive_braces_experimental` | **Overlaps** | **`Missing`** | Experimental; superseded by `ASCA0001` (`BlockStart`/`BlockEnd`). |
| `IDE2003` | Blank line required between block and subsequent statement | `dotnet_style_allow_statement_immediately_after_block_experimental` | **Overlaps** | **`Missing`** | Experimental; superseded by `ASCA0001` (`BlockFormatter`). |
| `IDE2004` | Blank line not allowed after constructor initializer colon | `csharp_style_allow_blank_line_after_colon_in_constructor_initializer_experimental` | **Overlaps** | **`Missing`** | Experimental; superseded by `ASCA0001` (`ConstructorInitializerFormatter`). |
| `IDE2005` | Blank line not allowed after conditional expression token | `csharp_style_allow_blank_line_after_token_in_conditional_expression_experimental` | **Overlaps** | **`Missing`** | Experimental; superseded by `ASCA0001` (`ConditionalExpressionFormatter`). |
| `IDE2006` | Blank line not allowed after arrow expression clause token | `csharp_style_allow_blank_line_after_token_in_arrow_expression_clause_experimental` | **Overlaps** | **`Missing`** | Experimental; superseded by `ASCA0001` (`ArrowExpressionClauseFormatter`). |

### 4.2 Naming (1 rule)

| ID | Title | Key `.editorconfig` Option(s) | `ASCA0001` Relation | Current Repo `.editorconfig` | Notes |
| --- | --- | --- | --- | --- | --- |
| `IDE1006` | Naming styles | `dotnet_naming_rule.*`, `dotnet_naming_symbols.*`, `dotnet_naming_style.*` | Complementary (orthogonal) | `warning` (`none` in tests) | Covers capitalization, prefixes (`_`, `I`), suffixes (`Async`). Repo defines 8 custom naming rules. |

### 4.3 Unnecessary Code & Suppressions (19 rules)

| ID | Title | Key `.editorconfig` Option(s) | `ASCA0001` Relation | Current Repo `.editorconfig` | Notes |
| --- | --- | --- | --- | --- | --- |
| `IDE0004` | Remove unnecessary cast | *(none)* | Complementary (orthogonal) | `warning` | Removes redundant type casts. |
| `IDE0005` | Remove unnecessary import | *(none)* | Complementary (orthogonal) | `warning` | Removes unused `using`s. Requires `<GenerateDocumentationFile>` or IDE in some cases. |
| `IDE0035` | Remove unreachable code | *(none)* | Complementary (orthogonal) | `warning` | Complements compiler `CS0162` with code fix. |
| `IDE0051` | Remove unused private member | *(none)* | Complementary (orthogonal) | `warning` | Dead private fields/methods/types. |
| `IDE0052` | Remove unread private member | *(none)* | Complementary (orthogonal) | `warning` | Written-only private fields/properties. |
| `IDE0058` | Remove unused expression value | `csharp_style_unused_value_expression_statement_preference` | Complementary (orthogonal) | `none` | Requires `_ =` discard for ignored return values; noisy if enabled globally. |
| `IDE0059` | Remove unnecessary value assignment | `csharp_style_unused_value_assignment_preference` | Complementary (orthogonal) | `warning` | Dead stores to locals/parameters. |
| `IDE0060` | Remove unused parameter | `dotnet_code_quality_unused_parameters` | Complementary (orthogonal) | `warning` | Options: `all` or `non_public`. |
| `IDE0076` | Remove invalid global `SuppressMessageAttribute` | *(none)* | Complementary (orthogonal) | `warning` | Validates `GlobalSuppressions.cs`. |
| `IDE0077` | Avoid legacy format target in global `SuppressMessageAttribute` | *(none)* | Complementary (orthogonal) | `warning` | Enforces DocId target format. |
| `IDE0079` | Remove unnecessary suppression | `dotnet_remove_unnecessary_suppression_exclusions` | Complementary (orthogonal) | `warning` | Flags stale `#pragma warning disable` / `[SuppressMessage]`. |
| `IDE0080` | Remove unnecessary suppression operator | *(none)* | Complementary (orthogonal) | `warning` | Redundant `!` on `is` / pattern expressions. |
| `IDE0100` | Remove unnecessary equality operator | *(none)* | Complementary (orthogonal) | `suggestion` | E.g., `x == true` → `x`. |
| `IDE0110` | Remove unnecessary discard | *(none)* | Complementary (orthogonal) | `warning` | E.g., `switch` discard `_` when redundant. |
| `IDE0240` | Nullable directive is redundant | *(none)* | Complementary (orthogonal) | `warning` | Redundant `#nullable enable/disable`. |
| `IDE0241` | Nullable directive is unnecessary | *(none)* | Complementary (orthogonal) | `warning` | `#nullable` in file with no nullable-affected code. |
| `IDE0370` | Remove unnecessary suppression | *(none)* | Complementary (orthogonal) | **`Missing`** | **New (.NET 9/10+):** flags unnecessary null-forgiving `!` when compiler already knows non-null. |
| `IDE0380` | Remove unnecessary `unsafe` modifier | *(none)* | Complementary (orthogonal) | **`Missing`** | **New (.NET 10+):** flags `unsafe` on types/methods/blocks with no unsafe operations. |
| `IDE0390` | Make method synchronous | *(none)* | Complementary (orthogonal) | **`Missing`** | **New (.NET 10/11):** flags non-override `async` methods/lambdas/local functions without `await`. |
| `IDE0391` | Make method synchronous | *(none)* | Complementary (orthogonal) | **`Missing`** | **New (.NET 10/11):** flags override/interface-impl `async` methods without `await` (careful: behavioral differences on exceptions). |

*(Note: 20 rows above counting `IDE0390` and `IDE0391` separately.)*

### 4.4 Language, Structure & Expression-Body Style (27 rules)

| ID | Title | Key `.editorconfig` Option(s) | `ASCA0001` Relation | Current Repo `.editorconfig` | Notes |
| --- | --- | --- | --- | --- | --- |
| `IDE0007` | Use `var` instead of explicit type | `csharp_style_var_for_built_in_types`, `_when_type_is_apparent`, `_elsewhere` | Complementary (orthogonal) | `none` | Pair with `IDE0008`; repo enforces explicit types (`false` for all 3). |
| `IDE0008` | Use explicit type instead of `var` | Same 3 `csharp_style_var_*` options | Complementary (orthogonal) | `warning` | Enforces explicit types. |
| `IDE0010` | Add missing cases to switch statement | *(none)* | Complementary (orthogonal) | `suggestion` | Completeness for `switch` statements. |
| `IDE0011` | Add braces | `csharp_prefer_braces` | Complementary (layout-adjacent) | `warning` | Inserts `{ }` around embedded statements; `ASCA0001` formats the resulting block. |
| `IDE0016` | Use throw expression | `csharp_style_throw_expression` | Complementary (layout-adjacent) | `none` | `?? throw new ...` vs `if (...) throw`. |
| `IDE0017` | Use object initializers | `dotnet_style_object_initializer` | Complementary (layout-adjacent) | `suggestion` | `ASCA0001` formats resulting initializer. |
| `IDE0018` | Inline variable declaration | `csharp_style_inlined_variable_declaration` | Complementary (orthogonal) | `suggestion` | `out int x` inline. |
| `IDE0021` | Use expression body for constructors | `csharp_style_expression_bodied_constructors` | Complementary (layout-adjacent) | `none` | `ASCA0001` formats both block and `=>` forms. |
| `IDE0022` | Use expression body for methods | `csharp_style_expression_bodied_methods` | Complementary (layout-adjacent) | `none` | Same. |
| `IDE0023` | Use expression body for conversion operators | `csharp_style_expression_bodied_operators` | Complementary (layout-adjacent) | `none` | Same. |
| `IDE0024` | Use expression body for operators | `csharp_style_expression_bodied_operators` | Complementary (layout-adjacent) | `none` | Same. |
| `IDE0025` | Use expression body for properties | `csharp_style_expression_bodied_properties` | Complementary (layout-adjacent) | `none` | Same. |
| `IDE0026` | Use expression body for indexers | `csharp_style_expression_bodied_indexers` | Complementary (layout-adjacent) | `none` | Same. |
| `IDE0027` | Use expression body for accessors | `csharp_style_expression_bodied_accessors` | Complementary (layout-adjacent) | `none` | Same. |
| `IDE0032` | Use auto property | `dotnet_style_prefer_auto_properties` | Complementary (layout-adjacent) | `warning` | Collapses trivial backing-field properties. |
| `IDE0039` | Use local function instead of lambda | `csharp_style_prefer_local_over_anonymous_function` | Complementary (layout-adjacent) | `warning` | `Func<>` variable → local function. |
| `IDE0042` | Deconstruct variable declaration | `csharp_style_deconstructed_variable_declaration` | Complementary (orthogonal) | `suggestion` | Tuple deconstruction. |
| `IDE0045` | Use conditional expression for assignment | `dotnet_style_prefer_conditional_expression_over_assignment` | Complementary (layout-adjacent) | `suggestion` | `if/else` → `?:`; `ASCA0001` chops wide/nested ternaries. |
| `IDE0046` | Use conditional expression for return | `dotnet_style_prefer_conditional_expression_over_return` | Complementary (layout-adjacent) | `suggestion` | Same. |
| `IDE0050` | Convert anonymous type to tuple | *(none)* | Complementary (orthogonal) | `suggestion` | Anonymous type → value tuple. |
| `IDE0053` | Use expression body for lambdas | `csharp_style_expression_bodied_lambdas` | Complementary (layout-adjacent) | `suggestion` | Block lambda → expression lambda. |
| `IDE0054` | Use compound assignment | `dotnet_style_prefer_compound_assignment` | Complementary (orthogonal) | `suggestion` | `x = x + 1` → `x += 1`. |
| `IDE0061` | Use expression body for local functions | `csharp_style_expression_bodied_local_functions` | Complementary (layout-adjacent) | `none` | `ASCA0001` formats both forms. |
| `IDE0063` | Use simple `using` statement | `csharp_prefer_simple_using_statement` | Complementary (layout-adjacent) | `warning` | `using var x = ...;` reduces nesting depth. |
| `IDE0066` | Use switch expression | `csharp_style_prefer_switch_expression` | Complementary (layout-adjacent) | `suggestion` | `switch` statement → `switch` expression. |
| `IDE0072` | Add missing cases to switch expression | *(none)* | Complementary (orthogonal) | `suggestion` | Completeness for `switch` expressions. |
| `IDE0074` | Use coalesce compound assignment | `dotnet_style_prefer_compound_assignment` | Complementary (orthogonal) | `suggestion` | `x = x ?? y` → `x ??= y`. |

### 4.5 Pattern Matching & Null Checks (11 rules)

| ID | Title | Key `.editorconfig` Option(s) | `ASCA0001` Relation | Current Repo `.editorconfig` | Notes |
| --- | --- | --- | --- | --- | --- |
| `IDE0019` | Use pattern matching to avoid `as` followed by a `null` check | `csharp_style_pattern_matching_over_as_with_null_check` | Complementary (orthogonal) | `warning` | `if (o is T t)`. |
| `IDE0020` | Use pattern matching to avoid `is` check followed by a cast (with variable) | `csharp_style_pattern_matching_over_is_with_cast_check` | Complementary (orthogonal) | `warning` | `if (o is T t)`. |
| `IDE0029` | Null check can be simplified (ternary) | `dotnet_style_coalesce_expression` | Complementary (orthogonal) | `warning` | `x != null ? x : y` → `x ?? y`. |
| `IDE0030` | Null check can be simplified (nullable ternary) | `dotnet_style_coalesce_expression` | Complementary (orthogonal) | `warning` | Nullable value type `??`. |
| `IDE0031` | Use null propagation | `dotnet_style_null_propagation` | Complementary (orthogonal) | `suggestion` | `x != null ? x.M() : null` → `x?.M()`. |
| `IDE0038` | Use pattern matching to avoid `is` check followed by a cast (without variable) | `csharp_style_pattern_matching_over_is_with_cast_check` | Complementary (orthogonal) | `warning` | Inline cast after `is`. |
| `IDE0041` | Use `is null` check | `dotnet_style_prefer_is_null_check_over_reference_equality_method` | Complementary (orthogonal) | `warning` | `ReferenceEquals(x, null)` → `x is null`. |
| `IDE0078` | Use pattern matching | `csharp_style_prefer_pattern_matching` | Complementary (orthogonal) | `warning` | Conjunctive/disjunctive/relational patterns. |
| `IDE0083` | Use pattern matching (`not` operator) | `csharp_style_prefer_not_pattern` | Complementary (orthogonal) | `warning` | `!(x is T)` → `x is not T`. |
| `IDE0150` | Prefer `null` check over type check | `csharp_style_prefer_null_check_over_type_check` | Complementary (orthogonal) | `warning` | `x is object` → `x is not null`. |
| `IDE0170` | Simplify property pattern | `csharp_style_prefer_extended_property_pattern` | Complementary (orthogonal) | `warning` | `{ A: { B: 1 } }` → `{ A.B: 1 }`. |
| `IDE0260` | Use pattern matching (`as` with null check in expression) | `csharp_style_pattern_matching_over_as_with_null_check` | Complementary (orthogonal) | `warning` | Expression-form `as` + null check. |
| `IDE0270` | Null check can be simplified (`if` null check) | `dotnet_style_coalesce_expression` | Complementary (orthogonal) | `warning` | `if (x == null) throw` → `?? throw`. |

*(13 rules in this group.)*

### 4.6 Collection Expressions & Initializers (8 rules)

| ID | Title | Key `.editorconfig` Option(s) | `ASCA0001` Relation | Current Repo `.editorconfig` | Notes |
| --- | --- | --- | --- | --- | --- |
| `IDE0028` | Use collection initializers | `dotnet_style_collection_initializer`, `dotnet_style_prefer_collection_expression` | Complementary (layout-adjacent) | `none` | Converts `Add(...)` chains to `{ ... }` or `[...]`. |
| `IDE0300` | Use collection expression for array | `dotnet_style_prefer_collection_expression` | Complementary (layout-adjacent) | `suggestion` | `new[] { ... }` → `[...]`; `ASCA0001` formats collection expressions. |
| `IDE0301` | Use collection expression for empty | `dotnet_style_prefer_collection_expression` | Complementary (orthogonal) | `suggestion` | `Array.Empty<T>()` → `[]`. Overlaps `CA1825`. |
| `IDE0302` | Use collection expression for `stackalloc` | `dotnet_style_prefer_collection_expression` | Complementary (layout-adjacent) | `suggestion` | `stackalloc[] { ... }` → `[...]`. |
| `IDE0303` | Use collection expression for `Create()` | `dotnet_style_prefer_collection_expression` | Complementary (layout-adjacent) | `suggestion` | `ImmutableArray.Create(...)` → `[...]`. |
| `IDE0304` | Use collection expression for builder | `dotnet_style_prefer_collection_expression` | Complementary (layout-adjacent) | `suggestion` | `CreateBuilder()` → `[...]`. |
| `IDE0305` | Use collection expression for fluent | `dotnet_style_prefer_collection_expression` | Complementary (layout-adjacent) | `silent` | `.ToList()` / `.ToArray()` → `[.. x]`. |
| `IDE0306` | Use collection expression for `new` | `dotnet_style_prefer_collection_expression` | Complementary (layout-adjacent) | `suggestion` | `new List<int> { ... }` → `[...]`. |

### 4.7 Simplification, Qualification & Parentheses (19 rules)

| ID | Title | Key `.editorconfig` Option(s) | `ASCA0001` Relation | Current Repo `.editorconfig` | Notes |
| --- | --- | --- | --- | --- | --- |
| `IDE0001` | Simplify name | *(none)* | Complementary (orthogonal) | `warning` | Removes redundant namespace qualification. |
| `IDE0002` | Simplify member access | *(none)* | Complementary (orthogonal) | `warning` | Removes redundant type qualification on static access. |
| `IDE0003` | Name can be simplified (`this.`/`Me.`) | `dotnet_style_qualification_for_field`, `_property`, `_method`, `_event` | Complementary (orthogonal) | `warning` | Removes `this.` when options are `false`. |
| `IDE0009` | Member access should be qualified (`this.`/`Me.`) | Same 4 `dotnet_style_qualification_for_*` options | Complementary (orthogonal) | `none` | Opposite of `IDE0003`. |
| `IDE0033` | Use explicitly provided tuple name | `dotnet_style_explicit_tuple_names` | Complementary (orthogonal) | `warning` | `t.Item1` → `t.Name`. |
| `IDE0034` | Simplify `default` expression | `csharp_prefer_simple_default_expression` | Complementary (orthogonal) | `suggestion` | `default(T)` → `default`. |
| `IDE0037` | Use inferred member name | `dotnet_style_prefer_inferred_tuple_names`, `_anonymous_type_member_names` | Complementary (orthogonal) | `none` | `(a: a)` → `(a)`. |
| `IDE0047` | Remove unnecessary parentheses | `dotnet_style_parentheses_in_arithmetic_binary_operators`, `_relational_binary_operators`, `_other_binary_operators`, `_other_operators` | Complementary (layout-adjacent) | `warning` | Repo sets arithmetic to `never_if_unnecessary`. |
| `IDE0048` | Add parentheses for clarity | Same 4 `dotnet_style_parentheses_in_*` options | Complementary (layout-adjacent) | `warning` | Adds clarity parens for mixed precedence. |
| `IDE0049` | Use language keywords instead of framework type names | `dotnet_style_predefined_type_for_locals_parameters_members`, `_for_member_access` | Complementary (orthogonal) | `warning` | `Int32` → `int`, `String.Empty` → `string.Empty`. |
| `IDE0056` | Use index operator | `csharp_style_prefer_index_operator` | Complementary (orthogonal) | `warning` | `a[a.Length - 1]` → `a[^1]`. |
| `IDE0057` | Use range operator | `csharp_style_prefer_range_operator` | Complementary (orthogonal) | `warning` | `s.Substring(i)` → `s[i..]`. |
| `IDE0071` | Simplify interpolation | `dotnet_style_prefer_simplified_interpolation` | Complementary (orthogonal) | `warning` | `$"{x.ToString()}"` → `$"{x}"`. |
| `IDE0075` | Simplify conditional expression | `dotnet_style_prefer_simplified_boolean_expressions` | Complementary (orthogonal) | `warning` | `c ? true : false` → `c`. |
| `IDE0082` | Convert `typeof` to `nameof` | *(none)* | Complementary (orthogonal) | `warning` | `typeof(T).Name` → `nameof(T)`. |
| `IDE0090` | Simplify `new` expression | `csharp_style_implicit_object_creation_when_type_is_apparent` | Complementary (orthogonal) | `suggestion` | Target-typed `new()`. |
| `IDE0120` | Simplify LINQ expression | *(none)* | Complementary (orthogonal) | `warning` | `.Where(p).First()` → `.First(p)`. |
| `IDE0121` | Simplify LINQ type check and cast | *(none)* | Complementary (orthogonal) | `warning` | `.Where(x => x is T).Cast<T>()` → `.OfType<T>()`. |
| `IDE0200` | Remove unnecessary lambda expression | `csharp_style_prefer_method_group_conversion` | Complementary (orthogonal) | `warning` | `x => M(x)` → `M`. |
| `IDE0280` | Use `nameof` | *(none)* | Complementary (orthogonal) | `warning` | String literal matching parameter/member name → `nameof(...)`. Overlaps `CA1507`. |
| `IDE0340` | Use unbound generic type | `csharp_style_prefer_unbound_generic_type_in_nameof` | Complementary (orthogonal) | `warning` | `nameof(List<int>)` → `nameof(List<>)`. |
| `IDE0350` | Use implicitly typed lambda | `csharp_style_prefer_implicitly_typed_lambda_expression` | Complementary (orthogonal) | `suggestion` (option `false`) | `(int x) => ...` → `x => ...`. |
| `IDE0360` | Simplify property accessor | `csharp_style_prefer_simple_property_accessors` | Complementary (layout-adjacent) | **`Missing`** | **New (C# 13+):** `get { return field; }` → `get;` on `field`-backed properties. |

*(23 rules in this group.)*

### 4.8 Modifiers, Namespaces, Imports & Program Structure (14 rules)

| ID | Title | Key `.editorconfig` Option(s) | `ASCA0001` Relation | Current Repo `.editorconfig` | Notes |
| --- | --- | --- | --- | --- | --- |
| `IDE0036` | Order modifiers | `csharp_preferred_modifier_order` | Complementary (orthogonal) | `warning` | Enforces canonical modifier order. |
| `IDE0040` | Add accessibility modifiers | `dotnet_style_require_accessibility_modifiers` | Complementary (orthogonal) | `warning` | Options: `never`, `always`, `for_non_interface_members`, `omit_if_default`. |
| `IDE0044` | Add `readonly` modifier | `dotnet_style_readonly_field` | Complementary (orthogonal) | `warning` | Marks never-reassigned private fields `readonly`. |
| `IDE0062` | Make local function `static` | `csharp_prefer_static_local_function` | Complementary (orthogonal) | `warning` | Prevents accidental closure capture. |
| `IDE0064` | Make struct fields writable | *(none)* | Complementary (orthogonal) | `error` | Flags `readonly` fields in structs that assign `this = ...`. |
| `IDE0065` | `using` directive placement | `csharp_using_directive_placement` | Complementary (layout-adjacent) | `warning` | `outside_namespace` vs `inside_namespace`. |
| `IDE0073` | Use file header | `file_header_template` | Complementary (layout-adjacent) | `none` | Enforces copyright/license header. |
| `IDE0130` | Namespace does not match folder structure | `dotnet_style_namespace_match_folder` | Complementary (orthogonal) | `warning` | Keeps namespace aligned with directory path. |
| `IDE0160` | Use block-scoped namespace | `csharp_style_namespace_declarations` | Complementary (layout-adjacent) | `none` | Pair with `IDE0161`. |
| `IDE0161` | Use file-scoped namespace | `csharp_style_namespace_declarations` | Complementary (layout-adjacent) | `warning` (`file_scoped`) | Reduces nesting by one indent level; `ASCA0001` formats both. |
| `IDE0210` | Convert to top-level statements | `csharp_style_prefer_top_level_statements` | Complementary (layout-adjacent) | `suggestion` | Program entry-point style. |
| `IDE0211` | Convert to `Program.Main` style program | `csharp_style_prefer_top_level_statements` | Complementary (layout-adjacent) | `suggestion` | Opposite of `IDE0210`. |
| `IDE0250` | Struct can be made `readonly` | `csharp_style_prefer_readonly_struct` | Complementary (orthogonal) | `warning` | Prevents defensive struct copies. |
| `IDE0251` | Member can be made `readonly` | `csharp_style_prefer_readonly_struct_member` | Complementary (orthogonal) | `warning` | Marks non-mutating struct members `readonly`. |

### 4.9 Modern C#, Correctness & Performance Style (12 rules)

| ID | Title | Key `.editorconfig` Option(s) | `ASCA0001` Relation | Current Repo `.editorconfig` | Notes |
| --- | --- | --- | --- | --- | --- |
| `IDE0043` | Invalid format string | *(none)* | Complementary (orthogonal) | **`Missing`** | Flags invalid `string.Format` / composite format strings (IDE/diagnostic). |
| `IDE0070` | Use `System.HashCode.Combine` | `dotnet_prefer_system_hash_code` | Complementary (orthogonal) | `warning` | Modern `GetHashCode()` implementation. |
| `IDE0180` | Use tuple to swap values | `csharp_style_prefer_tuple_swap` | Complementary (orthogonal) | `suggestion` (option `false`) | `(a, b) = (b, a)`. |
| `IDE0220` | Add explicit cast in `foreach` loop | `dotnet_style_prefer_foreach_explicit_cast_in_source` | Complementary (orthogonal) | `warning` | Surfaces hidden `foreach` casts. |
| `IDE0221` | Add explicit cast | `dotnet_style_prefer_non_hidden_explicit_cast_in_source` | Complementary (orthogonal) | **`Missing`** | **New (.NET 10+):** surfaces hidden intermediate explicit casts (`(Derived)(Base)x`). |
| `IDE0230` | Use UTF-8 string literal | `csharp_style_prefer_utf8_string_literals` | Complementary (orthogonal) | `warning` | `new byte[] { ... }` → `"..."u8`. |
| `IDE0290` | Use primary constructor | `csharp_style_prefer_primary_constructors` | Complementary (layout-adjacent) | `silent` (option `false`) | C# 12 primary constructors. |
| `IDE0320` | Make anonymous function `static` | `csharp_prefer_static_anonymous_function` | Complementary (orthogonal) | `none` | Marks non-capturing lambdas/delegates `static`. |
| `IDE0330` | Prefer `System.Threading.Lock` | `csharp_prefer_system_threading_lock` | Complementary (orthogonal) | `warning` | .NET 9+ `Lock` type over `object` for `lock`. |
| `IDE0410` | Use labeled jump statement | `csharp_style_prefer_labeled_jump_statements` | Complementary (layout-adjacent) | **`Missing`** | **New (C# 15+ / .NET 11):** replaces `goto`/flag patterns with `break <label>` / `continue <label>`. |
| `IDE1005` | Use conditional delegate call | `csharp_style_conditional_delegate_call` | Complementary (orthogonal) | `warning` | `if (d != null) d()` → `d?.Invoke()`. |

*(11 rules in this group.)*

### 4.10 VB-Only & IDE-Internal / Editor-Only (5 rules)

| ID | Title | Key `.editorconfig` Option(s) | `ASCA0001` Relation | Current Repo `.editorconfig` | Notes |
| --- | --- | --- | --- | --- | --- |
| `IDE0081` | Remove `ByVal` | *(none)* | N/A | `none` | Visual Basic only. |
| `IDE0084` | Use pattern matching (`IsNot` operator) | `visual_basic_style_prefer_isnot_expression` | N/A | `none` | Visual Basic only. |
| `IDE0140` | Simplify object creation | `visual_basic_style_prefer_simplified_object_creation` | N/A | **`Missing`** | Visual Basic only (`Dim x As New T`). |
| `IDE1007` | The name does not exist in the current context | *(none)* | N/A | **`Missing`** | Non-configurable internal IDE diagnostic powering "Add using" / "Generate Type" quick fixes. |
| `IDE3000` | Implement with Copilot | *(none)* | N/A | `none` | Visual Studio Copilot IDE-only suggestion. |

*(Total across Sections 4.1–4.10: `8 + 1 + 20 + 27 + 13 + 8 + 23 + 14 + 11 + 5 = 130` documented `IDE*` rules.)*

---

## 5. Standard .NET Code Quality Diagnostics (`CA*`) Overview

The .NET SDK ships **332** documented `CA*` rules (plus 5 `IL3000`–`IL3005` single-file rules) ([Code quality rules](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/)). None of them conflict with `ASCA0001` layout.

### 5.1 Categories & Rule Counts

| Category | ID Range(s) | Approx. Count | Default-Enabled in .NET 10 / 11 (`AnalysisMode=Default`) | Official Doc Link |
| --- | --- | --- | --- | --- |
| **Design** | `CA1000`–`CA1070` | 49 | 0 warnings (enabled via `Recommended`/`All`; legacy `CA1005`, `CA1014`, `CA1017`, `CA1021`, `CA1045`, `CA1060` stay off even in `All`) | [Design rules](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/design-warnings) |
| **Documentation** | `CA1200` | 1 | 0 warnings | [Documentation rules](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/documentation-warnings) |
| **Globalization** | `CA1303`–`CA1311` | 8 | 0 warnings | [Globalization rules](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/globalization-warnings) |
| **Interoperability** | `CA1401`–`CA1422` | 8 | **5 warnings:** `CA1416`, `CA1417`, `CA1418`, `CA1420`, `CA1422` | [Interop rules](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/interoperability-warnings) |
| **Maintainability** | `CA1501`–`CA1517` | 15 | 0 warnings (code metrics `CA1501`/`1502`/`1505`/`1506`/`1509` stay off even in `All`) | [Maintainability rules](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/maintainability-warnings) |
| **Naming** | `CA1700`–`CA1727` | 16 | 0 warnings | [Naming rules](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/naming-warnings) |
| **Performance** | `CA1802`–`CA1878` | 68 | **1 error + 2 warnings:** `CA1856` (Error), `CA1831`, `CA1857` | [Performance rules](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/performance-warnings) |
| **Reliability** | `CA2000`–`CA2023` | 23 | **8 warnings:** `CA2013`, `CA2014`, `CA2015`, `CA2017`, `CA2018`, `CA2021`, `CA2022`, `CA2023` | [Reliability rules](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/reliability-warnings) |
| **Security** | `CA2100`–`CA2153`, `CA2300`–`CA2330`, `CA3001`–`CA3147`, `CA5350`–`CA5405` | 96 | 0 warnings in `Default` (elevated in `Minimum`/`Recommended`/`All`) | [Security rules](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/security-warnings) |
| **Usage** | `CA2200`–`CA2267` | 48 | **1 error + 12 (.NET 10) / 13 (.NET 11) warnings:** `CA2252` (Error), `CA2200`, `CA2247`, `CA2255`–`CA2261`, `CA2264`–`CA2266`, plus `CA2267` in .NET 11 | [Usage rules](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/usage-warnings) |
| **SingleFile** | `IL3000`–`IL3005` | 5 | Enabled when `<PublishSingleFile>true</PublishSingleFile>` | [Single-file warnings](https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file/warnings/overview) |
| **Style** | `IDE*` | 130 | Controlled via `EnforceCodeStyleInBuild` + `AnalysisModeStyle` (see Section 4) | [Code-style rules](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/) |

*(Default-enabled `CA*` totals: **29** errors/warnings in .NET 10; **30** in .NET 11 with `CA2267` added.)*

### 5.2 Notable `CA*` Rules Overlapping `IDE*` or Touching Style / Naming / Idioms

* **`CA1507` (Use `nameof` in place of string)** ↔ **`IDE0280` (Use `nameof`):** `CA1507` targets argument-exception parameter names; `IDE0280` covers broader `nameof` opportunities (e.g., `[CallerArgumentExpression]`, `INotifyPropertyChanged`). Safe together, slightly overlapping.
* **`CA1510` / `CA1511` / `CA1512` / `CA1513` (Throw helpers):** Suggest `ArgumentNullException.ThrowIfNull`, `ArgumentException.ThrowIfNullOrEmpty`, `ArgumentOutOfRangeException.ThrowIf*`, `ObjectDisposedException.ThrowIf` — interacts with `IDE0016`/`IDE0270` when guarding parameters.
* **`CA1515` (Consider making public types internal):** Style/API-surface hygiene for executables/internal libraries.
* **`CA1517` (.NET 10/11):** Prefer `ReadOnlySpan<T>` / `ReadOnlyMemory<T>` over `Span<T>` / `Memory<T>`.
* **`CA1707`–`CA1727` (Naming category):** Complements `IDE1006` (which only checks casing/prefix/suffix). `CA1707` forbids underscores in public identifiers (commonly disabled in test projects alongside `IDE1006`), `CA1710`/`CA1711` check standard suffixes (`Collection`, `Attribute`, `Exception`, etc.), `CA1715` checks `I`/`T` prefixes on interfaces/type parameters, `CA1716` avoids reserved keywords across languages, `CA1725` enforces matching base parameter names, `CA1727` enforces PascalCase in logging templates.
* **`CA1822` (Mark members as `static`):** Complements `IDE0062` (local functions) and `IDE0320` (lambdas) for class/struct methods.
* **`CA1825` (Avoid zero-length array allocations)** ↔ **`IDE0301` (Use collection expression for empty):** Both flag `new T[0]`; `CA1825` suggests `Array.Empty<T>()`, while `IDE0301` converts `Array.Empty<T>()` to `[]`.
* **`CA1859` (Use concrete types when possible for improved performance):** Performance-driven type-signature suggestion.
* **`CA1860`–`CA1878` (Modern .NET performance idioms):** `Any()` → `Count > 0` (`CA1860`), constant arrays (`CA1861`), `StringComparison` (`CA1862`), `CompositeFormat` (`CA1863`), `TryAdd` (`CA1864`), `char` overloads (`CA1865`–`CA1867`), `Set.Contains` (`CA1868`), cached `JsonSerializerOptions` (`CA1869`) / `SearchValues` (`CA1870`), `Convert.ToHexString*` (`CA1872`), `Regex.IsMatch`/`Count` (`CA1874`/`CA1875`), `Path.Combine`/`Join` (`CA1877`), `ReadOnlySpan` properties over `readonly` array fields (`CA1878`).

---

## 6. Preliminary Observations: Potential Gaps for Future `ASCA*` Diagnostics

Areas that **neither** standard Roslyn (`IDE*`/`CA*`) **nor** `ASCA0001` currently enforce at build time:

1. **Enforced `using` directive sorting & grouping without `IDE0055`:** Disabling `IDE0055` to avoid layout conflicts with `ASCA0001` also disables build-time enforcement of `dotnet_sort_system_directives_first` and `dotnet_separate_import_directive_groups` (only `IDE0005` removal and `IDE0065` placement remain).
2. **File-level hygiene enforced at build time:** `insert_final_newline`, `trim_trailing_whitespace` (inside comments / EOF), and `charset` are editor-only `.editorconfig` properties — not enforced by Roslyn build analyzers or `ASCA0001`.
3. **Multiple consecutive blank lines without experimental `IDE2000`:** `ASCA0001` intentionally preserves multiple blank lines between statements/members and at EOF; `IDE2000` is experimental and subject to removal.
4. **Member ordering & grouping inside types:** Neither Roslyn `IDE*`/`CA*` nor `ASCA0001` enforces member ordering (fields → constructors → properties → methods, public → internal → private, static → instance).
5. **One type per file / file name matching type name:** Roslyn has `IDE0130` (namespace matches folder), but no built-in rule for file name matching primary type name or single top-level type per file.
6. **Trailing commas in multiline collections / initializers / enums:** `ASCA0001` does not add or remove trailing comma tokens, and Roslyn has no `IDE*` rule for trailing-comma consistency.
7. **Parameter / argument / attribute ordering & XML doc completeness:** Beyond `CA1200` and compiler `CS1591`, Roslyn has no style rules for XML doc formatting or consistent attribute-list splitting (single `[A, B]` vs stacked `[A]\n[B]`).

---

## 7. Primary Sources

### Official Microsoft Learn Documentation
* Overview of .NET source code analysis: <https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/overview>
* Code-style rules index (`IDE*`): <https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/>
* Formatting rule (`IDE0055`): <https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0055>
* .NET formatting options: <https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/dotnet-formatting-options>
* C# formatting options: <https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/csharp-formatting-options>
* Code-style naming rules (`IDE1006`): <https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/naming-rules>
* Newest .NET 10/11 `IDE*` rules:
  * `IDE0221`: <https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0221>
  * `IDE0360`: <https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0360>
  * `IDE0370`: <https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0370>
  * `IDE0380`: <https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0380>
  * `IDE0390` / `IDE0391`: <https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0390-ide0391>
  * `IDE0410`: <https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0410>
  * `IDE1007`: <https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide1007>
  * `IDE2000` (and `IDE2001`–`IDE2006`): <https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide2000>
* Code quality rules index (`CA*`): <https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/>
* MSBuild properties for .NET SDK projects (`AnalysisLevel`, `AnalysisMode`, `EnforceCodeStyleInBuild`, `EnableNETAnalyzers`, `CodeAnalysisTreatWarningsAsErrors`): <https://learn.microsoft.com/en-us/dotnet/core/project-sdk/msbuild-props>
* `dotnet format` CLI reference: <https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-format>
* Choosing diagnostic IDs & `SYSLIB*` obsoletions: <https://learn.microsoft.com/en-us/dotnet/csharp/roslyn-sdk/choosing-diagnostic-ids>, <https://learn.microsoft.com/en-us/dotnet/fundamentals/syslib-diagnostics/obsoletions-overview>

### Repository Files Consulted
* [README.md](../../README.md)
* [docs/known-behavior.md](../known-behavior.md)
* [.editorconfig](../../.editorconfig)
* [Directory.Build.props](../../Directory.Build.props)
* [src/CodeAnalysis.CSharp/Rules/DiagnosticRules.cs](../../src/CodeAnalysis.CSharp/Rules/DiagnosticRules.cs)
* [src/CodeAnalysis.CSharp/Configuration/FormattingOptions.cs](../../src/CodeAnalysis.CSharp/Configuration/FormattingOptions.cs)
* [src/CodeAnalysis.CSharp/Configuration/FormattingOptionsBinder.cs](../../src/CodeAnalysis.CSharp/Configuration/FormattingOptionsBinder.cs)
* [src/CodeAnalysis.CSharp/BoundaryLayout.cs](../../src/CodeAnalysis.CSharp/BoundaryLayout.cs)
* [src/CodeAnalysis.CSharp/Formatting/Engine/GapTrivia.cs](../../src/CodeAnalysis.CSharp/Formatting/Engine/GapTrivia.cs)
* [src/CodeAnalysis.CSharp/Formatting/Syntax/Shared/SectionLayout.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/Shared/SectionLayout.cs)
* [src/CodeAnalysis.CSharp/Formatting/Syntax/CompilationUnitFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/CompilationUnitFormatter.cs)
* [src/CodeAnalysis.CSharp/Formatting/Syntax/UsingDirectiveFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/UsingDirectiveFormatter.cs)
* [src/CodeAnalysis.CSharp/Formatting/Syntax/BlockFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/BlockFormatter.cs)
* [src/CodeAnalysis.CSharp/Formatting/Syntax/IfStatementFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/IfStatementFormatter.cs)
* [src/CodeAnalysis.CSharp/Formatting/Syntax/SwitchStatementFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/SwitchStatementFormatter.cs)
* [src/CodeAnalysis.CSharp/Formatting/Syntax/SwitchSectionFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/SwitchSectionFormatter.cs)
* [src/CodeAnalysis.CSharp/Formatting/Syntax/LabeledStatementFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/LabeledStatementFormatter.cs)
* [src/CodeAnalysis.CSharp/Formatting/Syntax/InitializerExpressionFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/InitializerExpressionFormatter.cs)
* [src/CodeAnalysis.CSharp/Formatting/Syntax/AccessorListFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/AccessorListFormatter.cs)
* [src/CodeAnalysis.CSharp/Formatting/Syntax/CastExpressionFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/CastExpressionFormatter.cs)
* [src/CodeAnalysis.CSharp/Formatting/Syntax/ConditionalExpressionFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/ConditionalExpressionFormatter.cs)
* [src/CodeAnalysis.CSharp/Formatting/Syntax/ArrowExpressionClauseFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/ArrowExpressionClauseFormatter.cs)
* [src/CodeAnalysis.CSharp/Formatting/Syntax/ConstructorInitializerFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/ConstructorInitializerFormatter.cs)
* [src/CodeAnalysis.CSharp/Formatting/Syntax/QueryExpressionFormatter.cs](../../src/CodeAnalysis.CSharp/Formatting/Syntax/QueryExpressionFormatter.cs)

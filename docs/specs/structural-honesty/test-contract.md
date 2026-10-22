# Test Contract

## Global Rules

- Formatter tests are executable examples of agreed behavior, governed by the [source responsibilities](index.md#sources-and-status). Derive expectations from shared patterns and approved local decisions, not by copying current implementation output. Clarify new decisions in the implementation issue before asserting them.
- Apply this matrix to each implemented pattern and kind. Record its owned-boundary inventory, conditional applicability, and additional cases in the implementation issue while work is pending; completed tests become the concrete examples. Keep unresolved coverage in the coverage audit or an open issue rather than a parallel prose specification.

## Always Required

- canonical or no-diagnostic coverage
- non-canonical diagnostic-and-fix coverage
- idempotence coverage
- compilation safety for every fixer scenario

## Conditionally Applicable

When planning coverage, classify the following as `Applies`, `Does not apply`, or `Not implemented yet`. Give a reason for an inapplicable category and track unimplemented cases. All categories apply to the patterns migrated from the former syntax contracts unless a recorded exception says otherwise.

- trivia preservation
- nested or mixed constructs
- configuration variants
- unsupported-boundary behavior
- directive handling
- comment-placement edge cases

## Boundary Coverage

For each supported kind, enumerate direct child/token boundaries and state their owner, accepted placement, normalization, and delegated interiors. Coverage must distinguish observation of a descendant from permission to change it.

Inline space counts are outside formatter scope; preserving them is an incidental result of leaving them unspecified. Cover inline spacing incidentally in structural fixtures, rather than dedicated preservation tests or absent/excess-space/tab permutations at each boundary. Indentation, code-line breaks, and whitespace affecting width decisions still require coverage.

For every applicable boundary, cover equivalence classes rather than only ordinary examples:

- no break, an ordinary authored break, one blank line, multiple blank lines, and whitespace-only lines;
- correct and incorrect indentation, including tabs versus equal-length spaces and non-default indentation sizes;
- attachment boundaries and authored detached placement;
- same-line `//`, single-line `/* */`, multiline `/* */`, standalone comments, and combinations where ownership matters;
- token/entry ownership and comment interiors, including opening-delimiter comments;
- standalone comments guarding standalone punctuation: the applicable pattern's punctuation baseline, shared comment indentation, preserved comment/token order and code-line separation, and a following entry's required separate line;
- [standalone comment indentation](foundation.md#standalone-comment-indentation): positive/negative visual deltas, column-zero saturation, mixed tabs/spaces and space remainders, unchanged visual indentation with exterior style correction, exact internal LF/CRLF/CR (including mixed endings) and blank-line preservation, non-leading tabs, adjacent comments sharing a line, and code-attached trailing-comment interiors preserved when code moves;
- directives preserved exactly, including leading/trailing whitespace, contents/order, and terminating LF/CRLF/CR even with a different configured EOL; removable adjacent structural gaps, protected disabled text, and conditional branches exercised under both relevant symbol configurations;
- declaration-leading/trailing trivia, documentation, attributes, and adjacent sibling constructs;
- delegated child interiors preserved exactly by the current-kind operation, including malformed *formatting* of otherwise compiling syntax, literal contents, and multiline-comment interiors; composed results include independently supported descendants' own transformations;
- nested/mixed results labeled as current-kind-only or composed with other supported kinds;
- owned existing and introduced EOLs for LF, CRLF, and CR, with inference and invalid-setting fallback;
- width at limit minus one, exactly the limit, and limit plus one; normalized indentation, tabs contributing `indent_size` with default and non-default sizes, mixed tabs/spaces and tabs outside indentation, UTF-16 measurement of other characters, full-line prefixes/suffixes within the [owning measurement context](foundation.md#trigger-model), and exhausted fallback with no ineffective diagnostic.

For constructs with multiple eligible width-reduction steps, cover the [common right-to-left order](foundation.md#right-to-left-width-processing): a rightmost step that makes the affected lines fit without changing earlier parts, continued movement left when needed, and inapplicable steps skipped without reordering the remaining steps. Required child formatting must be reflected in composed expectations before fallbacks to its left.

Each applicable class needs accepted/no-diagnostic and/or diagnostic-plus-fix cases as appropriate, plus second-pass stability and compilation safety. Include representative interactions (for example, a blank-line gap containing a directive or comment), not merely isolated happy paths. A boundary excluded from a kind still needs a preservation/no-diagnostic test; it must not silently disappear from the inventory.

Owned indentation and line placement require fixes. Cover retained code-line separation at whitespace-only boundaries as well as comment/directive barriers. Removing structural blank lines must retain the final break except at explicitly permitted joining boundaries. Test these joins before multiline and width calculations, including removed triggers, recalculated child baselines, newly introduced leading parts, and protection by every non-whitespace trivia category. Test explicit part-movement exceptions in their owning syntax kind, including both qualifying cases and preservation when a precondition is absent. Preserved blank-line counts between statements and between declarations must not be mistaken for gaps to trim. Include representative interactions between configuration behavior and syntax-specific formatting.

At [guarded joining boundaries](attachment-and-delimiters.md#guarded-boundaries), cover following code initially sharing a multiline comment's final line, mixed same-line comment sequences, separation below those comments at the code's normal structural baseline, and already-inline single-line block comments that require no new separation.

## Compilation Safety

Formatting valid source must produce source that compiles under the same language version, references, and compilation options.

## Executable Case Organization

- Use the existing analyzer/code-fix harness with separate, parameterless `No_diagnostic_`, `Diagnostic_`, and `Fix_` cases and complete literal fixtures. A fixture's configuration, language version, and enabled owner set are part of its expectation.
- Keep representative pattern cases easy to find through the executable-contract map. Use concise test names and local comments to explain deliberate exceptions; the expected source is the concrete layout contract.
- Distinguish tests for an owner's preservation boundary from production-composed formatting. Partial support in a fixture is not a permanent exception to an agreed parent pattern.
- A behavior change updates the relevant shared rule only if the rule changes, plus affected executable cases and pending acceptance criteria. Do not copy the case into another Markdown gallery.
- Unresolved expectations remain explicitly skipped with the unresolved decision in their reason. Already-agreed regressions remain failures until fixed; skipping them is not contract reconciliation.

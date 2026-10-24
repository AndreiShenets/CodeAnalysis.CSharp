# Common formatting rules

Agreed cross-kind defaults and patterns live here, with applicability, structural-role mappings, and exceptions stated directly. Exact outputs and edge cases belong in reviewed tests. Explicit kind-specific exceptions must be agreed and tested. Terminology belongs in `GLOSSARY.md`, maintained through `domain-modeling`.

## Defaults

1. **Structural indentation:** derive indentation from structural relationships, not authored whitespace columns.
2. **Preservation:** preserve inline spacing and existing breaks except explicitly selected transformations.
3. **Protected content:** respect protected trivia and child interiors. Use shared operations for permitted ordinary-comment adjustments; preserving comments does not prohibit their agreed indentation correction. Reconcile protection cases for literal contents, disabled text, documentation, and directives with reviewed tests; existing shared trivia cases are in `tests/CodeAnalysis.CSharp.Tests/Extensions/SyntaxTriviaExtensionsTests.cs` and `tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests/SharedTriviaRegressionTests.cs`.
4. **Host applicability:** apply supported formatting across valid hosts unless explicitly excluded. An exclusion's exact scope matters; exclusion of one parent boundary does not automatically exclude every descendant, or vice versa.
5. **Width:** use width only to trigger agreed transformations. Preserve unavoidable overlong lines when no permitted transformation helps; width does not authorize arbitrary splitting.

If a default and an existing expectation disagree, surface the concrete case for review. Do not silently choose whichever is easiest to implement.

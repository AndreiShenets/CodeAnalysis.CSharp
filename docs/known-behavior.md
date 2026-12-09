# Known behavior

Behavior of ASCA0001 and its code fix that looks like a defect but is accepted. A finding that matches an entry here is not a new defect.

## By design

- **Caller-information values follow the source.** A fix that changes spacing changes the text a `CallerArgumentExpression` parameter captures (`Capture(1+2)` → `"1 + 2"`). A fix that adds or removes lines shifts a `CallerLineNumber` value, including under `#line`. Every formatter does this; avoiding it would mean never formatting call arguments or the lines above a call.
- **Raw-string indentation is layout.** Re-indenting a raw interpolated string can make the compiler emit an extra `AppendLiteral("")` for a custom interpolated-string handler. The re-indented layout is the expected output.
- **Code that doesn't compile is best effort.** Whatever the analyzer and fix do next to a node with a compile error is not a defect: layout and spacing changes beside it (`M(a:unknown)` → `M(a: unknown)` under CS0103), and a diagnostic the fix cannot remove (a width move next to an unknown type under CS0246). It works as it works until the code compiles.
- **Comment contents are not analyzed.** A comment, documentation comment included, only realigns to the syntax indentation as one block: every line shifts by the same amount. What the shift means inside the comment, such as CDATA text in a `/** */` comment, is not considered.
- **Only the supported language versions are targeted.** The formatter targets the C# versions of the supported .NET releases (.NET 10 and .NET 11). Output may use newer syntax, such as line breaks inside a non-verbatim interpolation, that fails under an older pinned `LangVersion` (CS8967 below C# 11).
- **Multiline interpolation brace/comma breaks are temporarily disabled for `dotnet format whitespace` compatibility.** Roslyn's `dotnet format whitespace` strips whitespace-only line breaks after `{`, after alignment `,`, and before `}` inside `InterpolationSyntax` (preserving comment-guarded breaks). To avoid an unresolvable conflict with plain `dotnet format`, `InterpolationFormatter` joins whitespace-only breaks at those boundaries and leaves multiline expressions attached to `{` and `}`. Revisit with each new .NET SDK version.

## Test coverage

- **The Roslyn 5.9 build is compiled, not tested.** CI builds the LTS package against Roslyn 5.9, but the test suite runs only against Roslyn 5.12.

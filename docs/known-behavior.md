# Known behavior

Behavior of ASCA0001 and its code fix that looks like a defect but is accepted. A finding that matches an entry here is not a new defect.

## By design

- **Caller-information values follow the source.** A fix that changes spacing changes the text a `CallerArgumentExpression` parameter captures (`Capture(1+2)` → `"1 + 2"`). A fix that adds or removes lines shifts a `CallerLineNumber` value, including under `#line`. Every formatter does this; avoiding it would mean never formatting call arguments or the lines above a call.
- **Raw-string indentation is layout.** Re-indenting a raw interpolated string can make the compiler emit an extra `AppendLiteral("")` for a custom interpolated-string handler. The re-indented layout is the expected output.
- **Code that doesn't compile is best effort.** Whatever the analyzer and fix do next to a node with a compile error is not a defect: layout and spacing changes beside it (`M(a:unknown)` → `M(a: unknown)` under CS0103), and a diagnostic the fix cannot remove (a width move next to an unknown type under CS0246). It works as it works until the code compiles.
- **Line-ending inference takes the first line break Roslyn sees.** Without `end_of_line`, that includes a Unicode separator (`U+2028`, `U+2029`, `U+0085`) inside a comment or string, which then becomes every inserted break. Such files are not realistic; set `end_of_line` for them.
- **Only the supported language versions are targeted.** The formatter targets the C# versions of the supported .NET releases (.NET 10 and .NET 11). Output may use newer syntax, such as line breaks inside a non-verbatim interpolation, that fails under an older pinned `LangVersion` (CS8967 below C# 11).

## Known limitations

Performance work is planned; these are known and not new findings:

- Multiline prediction cost doubles per nesting level.
- A document-wide Fix All is slow, and spacing checks are quadratic on large collections.
- Context rebuilds in `StructuralHonestyIndentationWalker.ReplaceInContext` cost about the tree depth per lookup.
- A chain of about 1,000 or more binary operands overflows Roslyn's recursive rewriter. Its test is skipped.

## Test coverage

- **The Roslyn 5.9 build is compiled, not tested.** CI builds the LTS package against Roslyn 5.9, but the test suite runs only against Roslyn 5.12.

## Not reproduced

Reported by an audit and dropped because no minimal input reproduced it:

- A conversion operator `=> new(value);` at `max_line_length = 25` that needs two passes.

# AndreiShenets.CodeAnalysis.CSharp

Opinionated C# Analysers and Formatters to format the code according to [structural honesty principles](https://github.com/AndreiShenets/AndreiShenets/blob/main/code-style-holy-wars/README.md).

The package intentionally exposes a minimal configuration surface using `.editorconfig` and leaves other formatting responsibilities to standard SDK and other package mechanisms.

### Supported .NET versions

The latest LTS and STS releases: currently .NET 10 and .NET 11. Each release ships as its own package version built for that SDK's Roslyn, so reference the major version that matches your SDK: `10.*` for the .NET 10 SDK and `11.*` for the .NET 11 SDK. A floating `*` version resolves to the newest package, which an older SDK does not load.

### Rules

All rules are warnings by default and have a code fix.

- `ASCA0001` — code layout follows structural honesty.
- `ASCA0002` — a `using` directive is unused. It finds the same usings as `IDE0005` but also works in `dotnet build` without `GenerateDocumentationFile`, so turn `IDE0005` off. To see usages in documentation comments, such a build compiles the project in memory a second time. Files with `#if`-disabled code or compile errors are skipped; a `global using` is reported only when no project file has either.
- `ASCA0003` — `using` directives are unsorted or have blank lines between them. The order is `global` usings, then namespaces, `static` usings and aliases, with `System` first and the rest alphabetical. It has no settings and matches the IDE's "Sort Usings" with `dotnet_sort_system_directives_first = true` and `dotnet_separate_import_directive_groups = false`. A list with a preprocessor directive inside it is skipped.
- `ASCA0004` — the end of the file does not match `insert_final_newline`. `true` requires a final newline and allows extra ones; `false` allows none. Without the setting, and in empty files, nothing is reported.
- `ASCA0005` — a file is not saved in the `.editorconfig` `charset`. Only `utf-8` (no BOM) and `utf-8-bom` are checked. It reports in builds, not while typing, and `dotnet format` fixes it. Convert files in a legacy code page such as Windows-1252 by hand first: the code fix skips them, but the whitespace step of `dotnet format` guesses the code page and can corrupt non-ASCII text. With `charset = utf-8`, do not set the MSBuild `CodePage` property to `65001`, because every file then looks like it has a BOM.
- `ASCA0006` — a line ends with whitespace while `trim_trailing_whitespace = true`. Comments, documentation comments and directives are checked too. String contents and `#if`-disabled code stay as written, and files with syntax errors are skipped.

### Configuration

Structural honesty reads its configuration from `.editorconfig` files. Example:

```ini
root = true

[*.cs]
max_line_length = 120
indent_style = space
indent_size = 4
end_of_line = lf
charset = utf-8
trim_trailing_whitespace = true
```

Supported settings:

- `max_line_length` with default `120` when omitted or invalid
- `indent_style` with default `space` when omitted or invalid
- `indent_size` with default `4` when omitted, invalid, or outside `1`–`16`
- `end_of_line` with no package-specific default; when omitted or invalid, the formatter preserves inferred line endings from the input
- `insert_final_newline` with no package-specific default; when omitted or invalid, the end of the file is not checked
- `charset` with no default; read only by `ASCA0005`, which checks nothing when it is omitted or not a UTF-8 one
- `trim_trailing_whitespace` with no default; read only by `ASCA0006`, which checks nothing unless it is `true`
- `asca_dotnet_format_compatibility` with default `true` when omitted or invalid

Setting behavior:

- `max_line_length` one of the markers to trigger reformatting to the canonical multiline layout
- `indent_style` indentation style to be applied when reformatting
- `indent_size` in case of `space` indentation style, the indentation size to be applied
- `end_of_line` forces a specific line-ending style when set to `lf`, `cr`, or `crlf`; otherwise the formatter preserves inferred input line endings
- `insert_final_newline` requires (`true`) or forbids (`false`) a newline at the end of the file; a missing one is added with the `end_of_line` or inferred line ending
- `asca_dotnet_format_compatibility` when `true` (default), adjusts `ASCA0001` layouts that would otherwise oscillate with plain `dotnet format` (Roslyn's `dotnet format whitespace` phase): multiline interpolation brace/comma breaks, multiline `with` initializer braces, multiline `switch` expression braces, and multiline property pattern `{ ... }` placement and brace alignment. Set to `false` for pure Structural Honesty layout when not running `dotnet format whitespace`.

For a complete recommended `.editorconfig` pairing this package with standard .NET / Roslyn diagnostics (disabling conflicting `IDE0055` and `IDE2001`–`IDE2006`), see this repository's [`.editorconfig`](.editorconfig).

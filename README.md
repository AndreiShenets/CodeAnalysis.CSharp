# AndreiShenets.CodeAnalysis.CSharp

Opinionated C# Analysers and Formatters to format the code according to [structural honesty principles](https://github.com/AndreiShenets/AndreiShenets/blob/main/code-style-holy-wars/README.md).

The package intentionally exposes a minimal configuration surface using `.editorconfig` and leaves other formatting responsibilities to standard SDK and other package mechanisms.

### Supported .NET versions

The latest LTS and STS releases: currently .NET 10 and .NET 11. Each release ships as its own package version built for that SDK's Roslyn, so reference the major version that matches your SDK: `10.*` for the .NET 10 SDK and `11.*` for the .NET 11 SDK. A floating `*` version resolves to the newest package, which an older SDK does not load.

### Configuration

Structural honesty reads its configuration from `.editorconfig` files. Example:

```ini
root = true

[*.cs]
max_line_length = 120
indent_style = space
indent_size = 4
end_of_line = lf
```

Supported settings:

- `max_line_length` with default `120` when omitted or invalid
- `indent_style` with default `space` when omitted or invalid
- `indent_size` with default `4` when omitted, invalid, or outside `1`–`16`
- `end_of_line` with no package-specific default; when omitted or invalid, the formatter preserves inferred line endings from the input

Setting behavior:

- `max_line_length` one of the markers to trigger reformatting to the canonical multiline layout
- `indent_style` indentation style to be applied when reformatting
- `indent_size` in case of `space` indentation style, the indentation size to be applied
- `end_of_line` forces a specific line-ending style when set to `lf`, `cr`, or `crlf`; otherwise the formatter preserves inferred input line endings

For a complete recommended `.editorconfig` pairing this package with standard .NET / Roslyn diagnostics (disabling conflicting `IDE0055` and `IDE2001`–`IDE2006`), see this repository's [`.editorconfig`](.editorconfig).

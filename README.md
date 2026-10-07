# AndreiShenets.CodeAnalysis.CSharp

Opinionated C# Analysers and Formatters to format the code according to [structural honesty principles](https://github.com/AndreiShenets/AndreiShenets/blob/main/code-style-holy-wars/README.md).

## Links

- [Repository structure](docs/repository-structure.md)
- [Domain glossary](GLOSSARY.md)
- [Specs, examples, and source status](docs/specs/structural-honesty/index.md)

## PR validation

[GitHub Actions](.github/workflows/pr-validation.yml) builds the solution and runs the full test suite on pull requests using an Ubuntu runner and the SDK policy in `global.json`. Superseded runs are cancelled, and each job has a 15-minute timeout. The workflow can also be run manually from the Actions tab after it reaches the default branch.

Run the same checks locally:

```sh
dotnet restore CodeAnalysis.CSharp.slnx
dotnet build CodeAnalysis.CSharp.slnx --configuration Release --no-restore
dotnet test --solution CodeAnalysis.CSharp.slnx --configuration Release --no-build
```

To require validation before merging, configure the `Build and test` status check as required in the target branch's protection rule or ruleset after its first run.

## Structural Honesty

Structural honesty is an opinionated formatter packaged as one analyzer/code-fix pair under `ASCA0001`.
The style allows multiple accepted layouts while enforcing structural grouping and alignment.
The package intentionally exposes a minimal configuration surface using `.editorconfig` and leaves other formatting responsibilities to standard SDK and other package mechanisms.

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

- `max_line_length` with default `120`
- `indent_style` with default `space` when omitted or invalid
- `indent_size` with default `4` when omitted or invalid
- `end_of_line` with no package-specific default; when omitted or invalid, the formatter preserves inferred line endings from the input

Setting behavior:

- `max_line_length` one of the markers to trigger reformatting to the canonical multiline layout
- `indent_style` indentation style to be applied when reformatting
- `indent_size` in case of `space` indentation style, the indentation size to be applied
- `end_of_line` forces a specific line-ending style when set to `lf`, `cr`, or `crlf`; otherwise the formatter preserves inferred input line endings

# Formatter performance fixture

This project contains synthetic, in-memory projection exhibits. It is a fixed baseline corpus, not a formatter test suite, benchmark runner, or solution-scale stress test. Some layouts intentionally need formatting; keep the checked-in inputs unchanged between measurements.

- `Program.cs` combines top-level statements, async local functions, fluent setup, queries, and rendering.
- `Exhibits/` mixes small declarations with a larger class containing constructors, properties, events, and iterator and async methods.
- `Scenarios/` has both short and long test-shaped files with builders, assertions, raw strings, and async streams. It does not depend on a test framework.
- `Syntax/` covers less common forms, including interop, aliases, directives, function pointers, and C# preview syntax. `UnknownAccessorDeclaration` is omitted because it requires malformed source.

## Use the fixture

The fixture is kept outside the main solution so its preview syntax does not set the SDK requirements for ordinary solution builds. From the repository root with the .NET 11 SDK, build the project directly to restore the workspace and build the local analyzer and code-fix assemblies:

```sh
dotnet build tests/Sample.Project/Sample.Project.csproj
```

The build checks compilation without running analyzers on the fixture. To check for formatter changes without writing them, use:

```sh
dotnet format analyzers tests/Sample.Project/Sample.Project.csproj --no-restore --diagnostics ASCA0001 --verify-no-changes
```

The check can exit nonzero because the input intentionally includes formatting diagnostics. Measure check mode and applying fixes separately. To measure applying fixes, omit `--verify-no-changes` and start each run from the same unformatted inputs in a disposable checkout. Warm up before timing and keep the SDK and diagnostic filter fixed for comparisons.

The optional fixture scenarios exercise the synthetic code, not the formatter:

```sh
dotnet run --project tests/Sample.Project/Sample.Project.csproj --no-build -- scenarios
```

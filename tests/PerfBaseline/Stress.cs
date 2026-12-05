using System.Collections.Immutable;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace PerfBaseline;

/// <summary>A single-document AdhocWorkspace project with default analyzer options (no .editorconfig).</summary>
internal sealed class InMemoryDocument
{
    private static readonly Lazy<ImmutableArray<MetadataReference>> References =
        new(
            () =>
                ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                    .Split(Path.PathSeparator)
                    .Where(path => Path.GetFileName(path) is var name && (name.StartsWith("System.") || name is "netstandard.dll" or "mscorlib.dll"))
                    .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
                    .ToImmutableArray()
        );

    private InMemoryDocument(Document document, SyntaxTree tree, Compilation compilation, AnalyzerConfigOptions options)
    {
        Document = document;
        Tree = tree;
        Compilation = compilation;
        Options = options;
    }

    internal Document Document { get; }

    internal SyntaxTree Tree { get; }

    internal Compilation Compilation { get; }

    internal AnalyzerConfigOptions Options { get; }

    internal static InMemoryDocument Create(string text)
    {
        AdhocWorkspace workspace = new();

        ProjectInfo projectInfo =
            ProjectInfo.Create(
                ProjectId.CreateNewId(),
                VersionStamp.Create(),
                "Stress",
                "Stress",
                LanguageNames.CSharp,
                compilationOptions: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary),
                parseOptions: new CSharpParseOptions(LanguageVersion.Preview),
                metadataReferences: References.Value
            );

        Project project = workspace.AddProject(projectInfo);
        Document document = workspace.AddDocument(project.Id, "Stress.cs", SourceText.From(text, Encoding.UTF8));
        SyntaxTree tree = document.GetSyntaxTreeAsync().GetAwaiter().GetResult()!;
        Compilation compilation = document.Project.GetCompilationAsync().GetAwaiter().GetResult()!;

        // Bind declarations once so every timed iteration starts from the same warm compilation.
        _ = compilation.GetDeclarationDiagnostics();

        AnalyzerConfigOptions options = document.Project.AnalyzerOptions.AnalyzerConfigOptionsProvider.GetOptions(tree);

        return new InMemoryDocument(document, tree, compilation, options);
    }
}

/// <summary>The stress inputs from issue #443.</summary>
internal static class Fixtures
{
    internal static string Nested(int depth) =>
        "class C\n{\n    int M(int x) => x;\n\n    void N()\n    {\n        var x = "
        + string.Concat(Enumerable.Repeat("M(", depth))
        + "0"
        + new string(')', depth)
        + ";\n    }\n}\n";

    internal static string Collection(int entries) =>
        "class C\n{\n    int[] items =\n        [\n"
        + string.Concat(Enumerable.Repeat("            1,\n", entries))
        + "        ];\n}\n";

    internal static string Methods(int count) =>
        "class C\n{\n"
        + string.Concat(
            Enumerable.Range(0, count)
                .Select(index => $"    void M{index}(int a, int b) {{ var x = a + b; if (x > 0) {{ x++; }} }}\n")
        )
        + "}\n";

    internal static string Fields(int count) =>
        "class C\n{\n"
        + string.Concat(Enumerable.Range(0, count).Select(index => $"    int x{index}=1;\n"))
        + "}\n";

    internal static string Binary(int operands) =>
        "class C\n{\n    int M(int a)\n    {\n        return "
        + string.Join(" + ", Enumerable.Repeat("a", operands))
        + ";\n    }\n}\n";

    internal static string For(string @case, int size) =>
        @case switch
        {
            "nested" => Nested(size),
            "collection" => Collection(size),
            "methods" => Methods(size),
            "fields" => Fields(size),
            "binary" => Binary(size),
            _ => throw new ArgumentException($"Unknown case '{@case}'")
        };
}

internal sealed record StressCase(
    string Name,
    int WarmupSize,
    int[] Sizes,
    string[] Ops,
    int[] ChildSizes,
    TimeSpan? Timeout
);

internal static class StressScenarios
{
    internal static readonly StressCase[] Cases =
        [
            new("nested", 8, [10, 12, 13, 14, 15, 16], ["Analyze"], [], TimeSpan.FromSeconds(30)),
            new("collection", 1000, [4000, 8000, 16000], ["Analyze"], [], null),
            new("methods", 100, [250, 500, 1000], ["Analyze", "Fix"], [], null),
            new("fields", 20, [50, 100, 200], ["Analyze", "Fix", "FixAll"], [], null),
            new("binary", 100, [200, 400, 700], ["Analyze", "Fix"], [1000, 1500], null)
        ];

    internal static List<Series> Run(Engine engine, HarnessOptions options)
    {
        List<Series> results = [];

        foreach (StressCase stressCase in Cases.Where(stressCase => options.Cases.Contains(stressCase.Name)))
        {
            Console.WriteLine($"Stress case '{stressCase.Name}'");
            Warmup(engine, stressCase);

            foreach (int size in stressCase.Sizes)
            {
                List<Series> sizeResults = [];

                foreach (string op in stressCase.Ops)
                {
                    sizeResults.Add(RunOp(engine, stressCase.Name, size, op, options.Iterations, options.Budget, stressCase.Timeout));
                }

                results.AddRange(sizeResults);

                // A timed-out size makes every larger size slower still; record the cap and stop.
                if (sizeResults.Any(series => series.Outcome.StartsWith("timed out", StringComparison.Ordinal)))
                {
                    foreach (int skipped in stressCase.Sizes.SkipWhile(candidate => candidate != size).Skip(1))
                    {
                        results.Add(
                            new Series { Scenario = "stress", Case = stressCase.Name, Size = $"{skipped}", Op = "Analyze", Outcome = $"skipped: {size} timed out" }
                        );
                    }

                    break;
                }
            }

            foreach (int size in stressCase.ChildSizes)
            {
                foreach (string op in stressCase.Ops)
                {
                    results.Add(RunChild(stressCase.Name, size, op, options));
                }
            }
        }

        return results;
    }

    internal static void Warmup(Engine engine, StressCase stressCase)
    {
        InMemoryDocument document = InMemoryDocument.Create(Fixtures.For(stressCase.Name, stressCase.WarmupSize));

        foreach (string op in stressCase.Ops)
        {
            Measure.Warmup(
                $"{stressCase.Name}/{stressCase.WarmupSize}/{op}",
                3,
                TimeSpan.FromSeconds(30),
                () => _ = RunOpOnce(engine, document, op, PrepareFixAll(engine, document, op), CancellationToken.None)
            );
        }
    }

    internal static Series RunOp(Engine engine, string @case, int size, string op, int iterations, TimeSpan budget, TimeSpan? timeout)
    {
        InMemoryDocument document = InMemoryDocument.Create(Fixtures.For(@case, size));
        FixAllInput? fixAll = PrepareFixAll(engine, document, op);
        object? firstResult = null;

        Series series = new() { Scenario = "stress", Case = @case, Size = $"{size}", Op = op };

        Measure.Run(
            series,
            iterations,
            budget,
            timeout,
            token =>
            {
                (object result, Dictionary<string, object?> facts) = RunOpOnce(engine, document, op, fixAll, token);
                firstResult ??= result;

                return facts;
            }
        );

        Verify(engine, document, op, firstResult, series);

        return series;
    }

    internal sealed record FixAllInput(string EquivalenceKey, FixedDiagnosticProvider Diagnostics, int DiagnosticCount);

    internal static FixAllInput? PrepareFixAll(Engine engine, InMemoryDocument document, string op)
    {
        if (op != "FixAll")
        {
            return null;
        }

        (ImmutableArray<Diagnostic> diagnostics, _) =
            engine.AnalyzeWithDriverAsync(document.Compilation, document.Document.Project.AnalyzerOptions, CancellationToken.None)
                .GetAwaiter()
                .GetResult();

        string key =
            engine.GetEquivalenceKeyAsync(document.Document, diagnostics[0], CancellationToken.None).GetAwaiter().GetResult()
            ?? throw new InvalidOperationException("No code action registered");

        return new FixAllInput(
            key,
            new FixedDiagnosticProvider(new Dictionary<DocumentId, ImmutableArray<Diagnostic>> { [document.Document.Id] = diagnostics }),
            diagnostics.Length
        );
    }

    internal static (object Result, Dictionary<string, object?> Facts) RunOpOnce(
        Engine engine,
        InMemoryDocument document,
        string op,
        FixAllInput? fixAll,
        CancellationToken token
    )
    {
        switch (op)
        {
            case "Analyze":
            {
                int owners = engine.Analyze(document.Tree, document.Compilation, document.Options, token);

                return (owners, new() { ["owners"] = owners });
            }
            case "Fix":
            {
                SyntaxNode root = engine.Fix(document.Tree, document.Compilation, document.Options, token);

                return (root, new() { ["changed"] = !ReferenceEquals(root, document.Tree.GetRoot(token)) });
            }
            case "FixAll":
            {
                Solution solution =
                    engine.FixAllAsync(document.Document, FixAllScope.Document, fixAll!.EquivalenceKey, fixAll.Diagnostics, token)
                        .GetAwaiter()
                        .GetResult();

                SourceText text = solution.GetDocument(document.Document.Id)!.GetTextAsync(token).GetAwaiter().GetResult();

                return (text, new() { ["diagnostics"] = fixAll.DiagnosticCount });
            }
            default:
                throw new ArgumentException($"Unknown op '{op}'");
        }
    }

    /// <summary>Untimed checks on the first result: a fix converges, and Fix All matches a single fix.</summary>
    private static void Verify(Engine engine, InMemoryDocument document, string op, object? firstResult, Series series)
    {
        try
        {
            switch (op, firstResult)
            {
                case ("Fix", SyntaxNode root):
                {
                    string text = root.ToFullString();
                    InMemoryDocument fixedDocument = InMemoryDocument.Create(text);
                    series.Facts["ownersAfterFix"] = engine.Analyze(fixedDocument.Tree, fixedDocument.Compilation, fixedDocument.Options, CancellationToken.None);
                    series.Facts["outputLines"] = text.Count(character => character == '\n');

                    break;
                }
                case ("FixAll", SourceText text):
                {
                    string single = engine.Fix(document.Tree, document.Compilation, document.Options, CancellationToken.None).ToFullString();
                    series.Facts["fixAllEqualsSingleFix"] = text.ToString() == single;

                    break;
                }
            }
        }
        catch (Exception exception)
        {
            series.Facts["verifyError"] = $"{exception.GetType().Name}: {exception.Message}";
        }
    }

    /// <summary>Runs one case in a child process so a stack failure or a long run cannot take the harness down.</summary>
    private static Series RunChild(string @case, int size, string op, HarnessOptions options)
    {
        Series series = new() { Scenario = "stress", Case = @case, Size = $"{size}", Op = $"{op} (child process)" };

        ProcessStartInfo startInfo =
            new(Environment.ProcessPath!)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };

        foreach (string argument in new[] { "--child", "--case", @case, "--size", $"{size}", "--op", op, "--iterations", $"{options.Iterations}", "--budget", $"{options.Budget.TotalSeconds}" })
        {
            startInfo.ArgumentList.Add(argument);
        }

        Console.WriteLine($"  child: {@case}/{size}/{op}");
        Stopwatch stopwatch = Stopwatch.StartNew();
        using Process process = Process.Start(startInfo)!;
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();

        if (!process.WaitForExit(TimeSpan.FromMinutes(15)))
        {
            process.Kill(entireProcessTree: true);
            series.Outcome = "child timed out after 15 min";

            return series;
        }

        series.Facts["childExitCode"] = process.ExitCode;
        series.Facts["childWallMs"] = Math.Round(stopwatch.Elapsed.TotalMilliseconds, 1);

        string? resultLine =
            output.GetAwaiter().GetResult()
                .Split('\n')
                .Select(line => line.Trim())
                .LastOrDefault(line => line.StartsWith(ChildResultPrefix, StringComparison.Ordinal));

        if (resultLine is null)
        {
            string stderr = error.GetAwaiter().GetResult();
            series.Outcome = $"child crashed (exit {process.ExitCode}): {stderr[..Math.Min(400, stderr.Length)].ReplaceLineEndings(" ")}";

            return series;
        }

        ChildResult result = JsonSerializer.Deserialize<ChildResult>(resultLine[ChildResultPrefix.Length..])!;
        series.Iterations.AddRange(result.Iterations);
        series.Outcome = result.Outcome;

        foreach ((string key, JsonElement value) in result.Facts)
        {
            series.Facts[key] = value.ToString();
        }

        Console.WriteLine($"  child result: {series.MedianMs:N1} ms median, {series.Outcome}");

        return series;
    }

    internal const string ChildResultPrefix = "CHILD-RESULT:";

    internal sealed record ChildResult(List<Iteration> Iterations, Dictionary<string, JsonElement> Facts, string Outcome);

    /// <summary>Child process entry: warm up on the case's warmup size, then measure one op on one size.</summary>
    internal static int RunChildEntry(HarnessOptions options)
    {
        Engine engine = Engine.Load();
        StressCase stressCase = Cases.Single(candidate => candidate.Name == options.ChildCase);

        Warmup(engine, stressCase with { Ops = [options.ChildOp!] });

        Series series =
            RunOp(engine, options.ChildCase!, options.ChildSize, options.ChildOp!, options.Iterations, options.Budget, stressCase.Timeout);

        series.Facts["threadPoolThread"] = Thread.CurrentThread.IsThreadPoolThread;

        string json =
            JsonSerializer.Serialize(
                new
                {
                    series.Iterations,
                    Facts = series.Facts.ToDictionary(pair => pair.Key, pair => pair.Value?.ToString()),
                    series.Outcome
                }
            );

        Console.WriteLine(ChildResultPrefix + json);

        return 0;
    }
}

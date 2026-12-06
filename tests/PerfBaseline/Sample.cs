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

/// <summary>
/// tests/Sample.Project loaded into an AdhocWorkspace from the exact csc command line MSBuild produces for it
/// (references with the extern alias, parse and compilation options, sources and .editorconfig files).
/// </summary>
internal sealed class SampleProject
{
    private SampleProject(AdhocWorkspace workspace, ProjectId projectId, ImmutableArray<DocumentId> userDocuments, string projectDirectory)
    {
        Workspace = workspace;
        ProjectId = projectId;
        UserDocuments = userDocuments;
        ProjectDirectory = projectDirectory;
    }

    internal AdhocWorkspace Workspace { get; }

    internal ProjectId ProjectId { get; }

    /// <summary>The project's own .cs files, excluding generated obj/ sources.</summary>
    internal ImmutableArray<DocumentId> UserDocuments { get; }

    internal string ProjectDirectory { get; }

    internal Project Original => Workspace.CurrentSolution.GetProject(ProjectId)!;

    internal static SampleProject Load(string repo, string outDirectory)
    {
        string projectDirectory = Path.Combine(repo, "tests", "Sample.Project");
        string projectFile = Path.Combine(projectDirectory, "Sample.Project.csproj");
        string[] arguments = GetCompilerArguments(projectFile, outDirectory);

        CSharpCommandLineArguments parsed =
            CSharpCommandLineParser.Default.Parse(arguments, projectDirectory, sdkDirectory: null);

        if (parsed.Errors.Any(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error))
        {
            throw new InvalidOperationException("csc arguments did not parse: " + string.Join("; ", parsed.Errors));
        }

        ProjectId projectId = ProjectId.CreateNewId();

        List<DocumentInfo> documents =
            parsed.SourceFiles
                .Select(
                    source =>
                        DocumentInfo.Create(
                            DocumentId.CreateNewId(projectId),
                            Path.GetFileName(source.Path),
                            loader: TextLoader.From(TextAndVersion.Create(ReadText(source.Path), VersionStamp.Create(), source.Path)),
                            filePath: source.Path
                        )
                )
                .ToList();

        List<DocumentInfo> analyzerConfigs =
            parsed.AnalyzerConfigPaths
                .Select(
                    path =>
                        DocumentInfo.Create(
                            DocumentId.CreateNewId(projectId),
                            Path.GetFileName(path),
                            loader: TextLoader.From(TextAndVersion.Create(ReadText(path), VersionStamp.Create(), path)),
                            filePath: path
                        )
                )
                .ToList();

        List<MetadataReference> references =
            parsed.MetadataReferences
                .Select(
                    reference =>
                        (MetadataReference)MetadataReference.CreateFromFile(
                            Path.GetFullPath(reference.Reference, projectDirectory),
                            reference.Properties
                        )
                )
                .ToList();

        ProjectInfo projectInfo =
            ProjectInfo.Create(
                    projectId,
                    VersionStamp.Create(),
                    "Sample.Project",
                    "Sample.Project",
                    LanguageNames.CSharp,
                    filePath: projectFile,
                    compilationOptions: parsed.CompilationOptions,
                    parseOptions: parsed.ParseOptions,
                    documents: documents,
                    metadataReferences: references
                )
                .WithAnalyzerConfigDocuments(analyzerConfigs);

        AdhocWorkspace workspace = new();
        workspace.AddProject(projectInfo);

        string objDirectory = Path.Combine(projectDirectory, "obj") + Path.DirectorySeparatorChar;

        ImmutableArray<DocumentId> userDocuments =
            workspace.CurrentSolution.GetProject(projectId)!.Documents
                .Where(document => !document.FilePath!.StartsWith(objDirectory, StringComparison.OrdinalIgnoreCase))
                .OrderBy(document => document.FilePath, StringComparer.Ordinal)
                .Select(document => document.Id)
                .ToImmutableArray();

        Console.WriteLine(
            $"Sample.Project: {documents.Count} sources ({userDocuments.Length} user .cs), {references.Count} references, "
            + $"{analyzerConfigs.Count} analyzer configs, lang {parsed.ParseOptions.LanguageVersion}"
        );

        return new SampleProject(workspace, projectId, userDocuments, projectDirectory);
    }

    private static SourceText ReadText(string path)
    {
        using FileStream stream = File.OpenRead(path);

        return SourceText.From(stream, Encoding.UTF8);
    }

    /// <summary>
    /// Asks MSBuild for the csc arguments without compiling: a design-time style Compile with
    /// SkipCompilerExecution and ProvideCommandLineArgs, read back with -getItem. The JSON is kept in the out dir.
    /// </summary>
    private static string[] GetCompilerArguments(string projectFile, string outDirectory)
    {
        ProcessStartInfo startInfo =
            new("dotnet")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };

        foreach (string argument in new[]
                 {
                     "msbuild", projectFile, "-restore", "-nologo", "-t:Compile", "-p:Configuration=Release",
                     "-p:SkipCompilerExecution=true", "-p:ProvideCommandLineArgs=true", "-p:BuildProjectReferences=false",
                     "-p:BuildingInsideVisualStudio=true", "-getItem:CscCommandLineArgs"
                 })
        {
            startInfo.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(startInfo)!;
        Task<string> error = process.StandardError.ReadToEndAsync();
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"msbuild -getItem failed ({process.ExitCode}): {output} {error.Result}");
        }

        Directory.CreateDirectory(outDirectory);
        File.WriteAllText(Path.Combine(outDirectory, "sample-csc-args.json"), output);

        int jsonStart = output.IndexOf('{');
        using JsonDocument json = JsonDocument.Parse(output[jsonStart..]);

        string[] arguments =
            json.RootElement.GetProperty("Items").GetProperty("CscCommandLineArgs")
                .EnumerateArray()
                .Select(item => item.GetProperty("Identity").GetString()!)
                .ToArray();

        if (arguments.Length == 0)
        {
            throw new InvalidOperationException("MSBuild returned no csc arguments; CoreCompile was skipped.");
        }

        return arguments;
    }
}

internal static class SampleScenarios
{
    internal static List<Series> Run(Engine engine, HarnessOptions options, Dictionary<string, object?> verification)
    {
        Console.WriteLine("Sample.Project");
        SampleProject sample = SampleProject.Load(options.Repo, Path.GetDirectoryName(options.Out)!);
        Project original = sample.Original;
        Prepared unformatted = Prepare(original, sample.UserDocuments);

        LogOptions(unformatted, verification);

        // Format once in memory (repeat while owners remain, at most 3 passes) to get the IDE steady state.
        (Project formattedProject, Dictionary<DocumentId, string> firstPassText) = FormatInMemory(engine, sample, unformatted, verification);
        Prepared formatted = Prepare(formattedProject, sample.UserDocuments);

        if (options.CliFormatted is not null)
        {
            CompareWithCli(sample, unformatted, firstPassText, options.CliFormatted, verification);
        }

        (Dictionary<DocumentId, ImmutableArray<Diagnostic>> diagnostics, string equivalenceKey) =
            PrepareFixAll(engine, unformatted, verification);

        FixedDiagnosticProvider provider = new(diagnostics);

        // Warm every op on the whole project before timing anything.
        Measure.Warmup("sample analyze", 2, TimeSpan.FromSeconds(60), () => AnalyzeAll(engine, formatted, CancellationToken.None, null));
        Measure.Warmup("sample analyze unformatted", 2, TimeSpan.FromSeconds(60), () => AnalyzeAll(engine, unformatted, CancellationToken.None, null));
        Measure.Warmup("sample fix", 2, TimeSpan.FromSeconds(60), () => FixAll(engine, unformatted, CancellationToken.None, null));
        Measure.Warmup("sample driver", 2, TimeSpan.FromSeconds(60), () => _ = engine.AnalyzeWithDriverAsync(unformatted.Compilation, unformatted.Project.AnalyzerOptions, CancellationToken.None).GetAwaiter().GetResult());
        Measure.Warmup("sample fix all", 1, TimeSpan.FromSeconds(60), () => FixAllDocuments(engine, unformatted, equivalenceKey, provider, CancellationToken.None, null));

        List<Series> results = [];

        results.Add(PerDocument("Analyze (engine, formatted)", options, perDocument => AnalyzeAll(engine, formatted, CancellationToken.None, perDocument)));

        results.Add(
            PerDocument(
                "Analyze (engine, formatted, fresh compilation)",
                options,
                perDocument =>
                {
                    Compilation fresh =
                        CSharpCompilation.Create(
                            formatted.Compilation.AssemblyName,
                            formatted.Compilation.SyntaxTrees,
                            formatted.Compilation.References,
                            (CSharpCompilationOptions)formatted.Compilation.Options
                        );

                    return AnalyzeAll(engine, formatted with { Compilation = fresh }, CancellationToken.None, perDocument);
                }
            )
        );

        results.Add(PerDocument("Analyze (engine, unformatted)", options, perDocument => AnalyzeAll(engine, unformatted, CancellationToken.None, perDocument)));
        results.Add(Driver("Analyze (driver, formatted)", engine, formatted, options));
        results.Add(Driver("Analyze (driver, unformatted)", engine, unformatted, options));
        results.Add(PerDocument("Single fix (engine, per file)", options, perDocument => FixAll(engine, unformatted, CancellationToken.None, perDocument)));

        results.Add(
            PerDocument(
                "Fix All (Document scope per file)",
                options,
                perDocument => FixAllDocuments(engine, unformatted, equivalenceKey, provider, CancellationToken.None, perDocument)
            )
        );

        Series projectScope = new() { Scenario = "sample", Case = "Sample.Project", Size = $"{sample.UserDocuments.Length} files", Op = "Fix All (Project scope)" };
        Solution? projectResult = null;

        Measure.Run(
            projectScope,
            options.Iterations,
            options.Budget,
            null,
            token =>
            {
                Document first = unformatted.Project.GetDocument(sample.UserDocuments[0])!;
                Solution solution = engine.FixAllAsync(first, FixAllScope.Project, equivalenceKey, provider, token).GetAwaiter().GetResult();
                projectResult ??= solution;

                return new() { ["diagnostics"] = diagnostics.Values.Sum(list => list.Length) };
            }
        );

        if (projectResult is not null)
        {
            int equal =
                sample.UserDocuments.Count(
                    id =>
                        projectResult.GetDocument(id)!.GetTextAsync().GetAwaiter().GetResult().ToString()
                        == (firstPassText.TryGetValue(id, out string? text) ? text : unformatted.Project.GetDocument(id)!.GetTextAsync().GetAwaiter().GetResult().ToString())
                );

            projectScope.Facts["filesEqualToSingleFix"] = $"{equal}/{sample.UserDocuments.Length}";
        }

        results.Add(projectScope);

        return results;
    }

    internal sealed record Prepared(Project Project, Compilation Compilation, ImmutableArray<(DocumentId Id, string Name, SyntaxTree Tree, AnalyzerConfigOptions Options)> Documents);

    internal static Prepared Prepare(Project project, ImmutableArray<DocumentId> userDocuments)
    {
        Compilation compilation = project.GetCompilationAsync().GetAwaiter().GetResult()!;
        _ = compilation.GetDeclarationDiagnostics();

        ImmutableArray<(DocumentId, string, SyntaxTree, AnalyzerConfigOptions)> documents =
            userDocuments
                .Select(
                    id =>
                    {
                        Document document = project.GetDocument(id)!;
                        SyntaxTree tree = document.GetSyntaxTreeAsync().GetAwaiter().GetResult()!;
                        AnalyzerConfigOptions options = project.AnalyzerOptions.AnalyzerConfigOptionsProvider.GetOptions(tree);
                        string name = Path.GetRelativePath(Path.GetDirectoryName(project.FilePath)!, document.FilePath!).Replace('\\', '/');

                        return (id, name, tree, options);
                    }
                )
                .ToImmutableArray();

        return new Prepared(project, compilation, documents);
    }

    private static void LogOptions(Prepared prepared, Dictionary<string, object?> verification)
    {
        AnalyzerConfigOptions options = prepared.Documents[0].Options;
        string Value(string key) => options.TryGetValue(key, out string? value) ? value : "(unset)";

        verification["sampleOptions"] =
            $"max_line_length={Value("max_line_length")}, indent_size={Value("indent_size")}, end_of_line={Value("end_of_line")}";

        verification["sampleUserFiles"] = prepared.Documents.Length;
    }

    internal static Dictionary<string, object?> AnalyzeAll(Engine engine, Prepared prepared, CancellationToken token, Dictionary<string, List<double>>? perDocument)
    {
        int owners = 0;
        int files = 0;

        foreach ((_, string name, SyntaxTree tree, AnalyzerConfigOptions options) in prepared.Documents)
        {
            long start = Stopwatch.GetTimestamp();
            int count = engine.Analyze(tree, prepared.Compilation, options, token);
            Record(perDocument, name, start);

            owners += count;
            files += count > 0 ? 1 : 0;
        }

        return new() { ["owners"] = owners, ["filesWithOwners"] = files };
    }

    internal static Dictionary<string, object?> FixAll(Engine engine, Prepared prepared, CancellationToken token, Dictionary<string, List<double>>? perDocument)
    {
        int changed = 0;

        foreach ((_, string name, SyntaxTree tree, AnalyzerConfigOptions options) in prepared.Documents)
        {
            long start = Stopwatch.GetTimestamp();
            SyntaxNode root = engine.Fix(tree, prepared.Compilation, options, token);
            Record(perDocument, name, start);

            changed += ReferenceEquals(root, tree.GetRoot(token)) ? 0 : 1;
        }

        return new() { ["filesChanged"] = changed };
    }

    internal static Dictionary<string, object?> FixAllDocuments(
        Engine engine,
        Prepared prepared,
        string equivalenceKey,
        FixedDiagnosticProvider provider,
        CancellationToken token,
        Dictionary<string, List<double>>? perDocument
    )
    {
        int files = 0;
        int diagnostics = 0;

        foreach ((DocumentId id, string name, _, _) in prepared.Documents)
        {
            Document document = prepared.Project.GetDocument(id)!;
            int count = provider.GetDocumentDiagnosticsAsync(document, token).GetAwaiter().GetResult().Count();

            if (count == 0)
            {
                continue;
            }

            long start = Stopwatch.GetTimestamp();
            Solution solution = engine.FixAllAsync(document, FixAllScope.Document, equivalenceKey, provider, token).GetAwaiter().GetResult();
            _ = solution.GetDocument(id)!.GetTextAsync(token).GetAwaiter().GetResult();
            Record(perDocument, name, start);

            files++;
            diagnostics += count;
        }

        return new() { ["filesFixed"] = files, ["diagnostics"] = diagnostics };
    }

    private static void Record(Dictionary<string, List<double>>? perDocument, string name, long start)
    {
        if (perDocument is null)
        {
            return;
        }

        double ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;

        if (!perDocument.TryGetValue(name, out List<double>? list))
        {
            perDocument[name] = list = [];
        }

        list.Add(ms);
    }

    private static Series PerDocument(string op, HarnessOptions options, Func<Dictionary<string, List<double>>, Dictionary<string, object?>> body)
    {
        Dictionary<string, List<double>> perDocument = [];
        Series series = new() { Scenario = "sample", Case = "Sample.Project", Size = "27 files", Op = op };

        Measure.Run(series, options.Iterations, options.Budget, null, _ => body(perDocument));

        series.Facts["top5MedianMs"] =
            string.Join(
                ", ",
                perDocument
                    .Select(pair => (Name: pair.Key, Median: Series.Median(pair.Value)!.Value))
                    .OrderByDescending(pair => pair.Median)
                    .Take(5)
                    .Select(pair => $"{pair.Name} {pair.Median:N1}")
            );

        return series;
    }

    private static Series Driver(string op, Engine engine, Prepared prepared, HarnessOptions options)
    {
        List<double> analyzerMs = [];
        Series series = new() { Scenario = "sample", Case = "Sample.Project", Size = "whole compilation", Op = op };

        Measure.Run(
            series,
            options.Iterations,
            options.Budget,
            null,
            token =>
            {
                (ImmutableArray<Diagnostic> diagnostics, TimeSpan executionTime) =
                    engine.AnalyzeWithDriverAsync(prepared.Compilation, prepared.Project.AnalyzerOptions, token).GetAwaiter().GetResult();

                analyzerMs.Add(executionTime.TotalMilliseconds);

                return new() { ["diagnostics"] = diagnostics.Length };
            }
        );

        series.Facts["analyzerExecutionMedianMs"] = Math.Round(Series.Median(analyzerMs) ?? 0, 1);

        return series;
    }

    private static (Project Project, Dictionary<DocumentId, string> FirstPassText) FormatInMemory(
        Engine engine,
        SampleProject sample,
        Prepared unformatted,
        Dictionary<string, object?> verification
    )
    {
        Prepared current = unformatted;
        Dictionary<DocumentId, string> firstPass = [];
        List<int> ownersPerPass = [];

        for (int pass = 1; pass <= 3; pass++)
        {
            Solution solution = current.Project.Solution;

            foreach ((DocumentId id, _, SyntaxTree tree, AnalyzerConfigOptions options) in current.Documents)
            {
                SyntaxNode root = engine.Fix(tree, current.Compilation, options, CancellationToken.None);

                if (ReferenceEquals(root, tree.GetRoot()))
                {
                    continue;
                }

                string text = root.ToFullString();

                if (pass == 1)
                {
                    firstPass[id] = text;
                }

                solution = solution.WithDocumentText(id, SourceText.From(text, Encoding.UTF8));
            }

            current = Prepare(solution.GetProject(sample.ProjectId)!, sample.UserDocuments);
            int owners = (int)AnalyzeAll(engine, current, CancellationToken.None, null)["owners"]!;
            ownersPerPass.Add(owners);

            if (owners == 0)
            {
                break;
            }
        }

        verification["inMemoryFormatOwnersAfterEachPass"] = string.Join(", ", ownersPerPass);
        verification["inMemoryFirstPassChangedFiles"] = firstPass.Count;

        return (current.Project, firstPass);
    }

    private static (Dictionary<DocumentId, ImmutableArray<Diagnostic>> Diagnostics, string EquivalenceKey) PrepareFixAll(
        Engine engine,
        Prepared prepared,
        Dictionary<string, object?> verification
    )
    {
        (ImmutableArray<Diagnostic> all, _) =
            engine.AnalyzeWithDriverAsync(prepared.Compilation, prepared.Project.AnalyzerOptions, CancellationToken.None)
                .GetAwaiter()
                .GetResult();

        Dictionary<DocumentId, ImmutableArray<Diagnostic>> byDocument =
            prepared.Documents
                .Select(document => (document.Id, Diagnostics: all.Where(diagnostic => diagnostic.Location.SourceTree == document.Tree).ToImmutableArray()))
                .Where(pair => pair.Diagnostics.Length > 0)
                .ToDictionary(pair => pair.Id, pair => pair.Diagnostics);

        verification["driverDiagnosticsUnformatted"] = all.Length;
        verification["driverDiagnosticsPerFile"] =
            string.Join(", ", prepared.Documents.Select(document => $"{document.Name}={(byDocument.TryGetValue(document.Id, out ImmutableArray<Diagnostic> list) ? list.Length : 0)}"));

        Document first = prepared.Project.GetDocument(byDocument.Keys.First())!;

        string key =
            engine.GetEquivalenceKeyAsync(first, byDocument[first.Id][0], CancellationToken.None).GetAwaiter().GetResult()
            ?? throw new InvalidOperationException("No code action registered");

        return (byDocument, key);
    }

    /// <summary>Compares the in-memory first fix pass with the files dotnet format wrote on CLI run 1.</summary>
    private static void CompareWithCli(
        SampleProject sample,
        Prepared unformatted,
        Dictionary<DocumentId, string> firstPass,
        string cliDirectory,
        Dictionary<string, object?> verification
    )
    {
        int equal = 0;
        List<string> different = [];

        foreach ((DocumentId id, string name, SyntaxTree tree, _) in unformatted.Documents)
        {
            string cliPath = Path.Combine(cliDirectory, name);
            string expected = File.Exists(cliPath) ? File.ReadAllText(cliPath) : tree.GetText().ToString();
            string actual = firstPass.TryGetValue(id, out string? text) ? text : tree.GetText().ToString();

            if (expected.ReplaceLineEndings("\n") == actual.ReplaceLineEndings("\n"))
            {
                equal++;
            }
            else
            {
                different.Add(name);
            }
        }

        verification["inMemoryFirstPassEqualsCliRun1"] = $"{equal}/{unformatted.Documents.Length}";
        verification["inMemoryDiffersFromCli"] = string.Join(", ", different);
    }
}

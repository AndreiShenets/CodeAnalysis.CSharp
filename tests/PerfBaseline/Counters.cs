using System.Collections.Immutable;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;

namespace PerfBaseline;

/// <summary>
/// Reads the Interlocked counters that tests/PerfBaseline/counters.patch adds to src/ as
/// <c>AndreiShenets.CodeAnalysis.CSharp.PerfCounters</c>. Each workload runs once after a warmup between a reset
/// and a snapshot. Fields ending in Ticks are Stopwatch ticks and are reported in milliseconds.
/// </summary>
internal static class Counters
{
    private const string TypeName = "AndreiShenets.CodeAnalysis.CSharp.PerfCounters";

    internal static bool IsInstrumented(Engine engine) => engine.AnalyzerAssembly.GetType(TypeName) is not null;

    internal sealed record Workload(string Name, Action Warmup, Func<Dictionary<string, object?>> Run);

    internal sealed record Result(string Workload, double WallMs, Dictionary<string, object?> Facts, Dictionary<string, double> Counters);

    internal sealed record FixAllRow(string File, int Diagnostics, double FixCalls, double AnalyzeTreeCalls);

    internal sealed record Report(List<Result> Results, List<FixAllRow> PerDocumentFixAll);

    internal static Report Run(Engine engine, HarnessOptions options)
    {
        Type type = engine.AnalyzerAssembly.GetType(TypeName)!;
        MethodInfo reset = type.GetMethod("Reset", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;

        FieldInfo[] fields =
            type.GetFields(BindingFlags.Static | BindingFlags.Public)
                .Where(field => field.FieldType == typeof(long))
                .ToArray();

        List<Result> results = [];
        List<FixAllRow> perDocumentFixAll = [];

        foreach (Workload workload in Workloads.All(engine, options, perDocumentFixAll, type, fields))
        {
            Console.WriteLine($"Counters: {workload.Name}");
            workload.Warmup();
            reset.Invoke(null, null);

            Stopwatch stopwatch = Stopwatch.StartNew();
            Dictionary<string, object?> facts = workload.Run();
            stopwatch.Stop();

            Dictionary<string, double> snapshot = Snapshot(fields);
            results.Add(new Result(workload.Name, Math.Round(stopwatch.Elapsed.TotalMilliseconds, 1), facts, snapshot));
            Console.WriteLine("  " + string.Join(", ", snapshot.Where(pair => pair.Value != 0).Select(pair => $"{pair.Key}={pair.Value}")));
        }

        return new Report(results, perDocumentFixAll);
    }

    internal static Dictionary<string, double> Snapshot(FieldInfo[] fields) =>
        fields.ToDictionary(
            field => field.Name.EndsWith("Ticks", StringComparison.Ordinal) ? field.Name[..^5] + "Ms" : field.Name,
            field =>
            {
                long value = (long)field.GetValue(null)!;

                return field.Name.EndsWith("Ticks", StringComparison.Ordinal)
                    ? Math.Round(value * 1000.0 / Stopwatch.Frequency, 1)
                    : value;
            }
        );

    internal static string RenderMarkdown(Report report)
    {
        List<Result> results = report.Results;
        List<FixAllRow> perDocument = report.PerDocumentFixAll;
        StringBuilder builder = new();

        builder.AppendLine("### Counters (instrumented build, one run per workload after warmup)");
        builder.AppendLine();
        builder.AppendLine("| Counter | " + string.Join(" | ", results.Select(result => result.Workload)) + " |");
        builder.AppendLine("|---|" + string.Concat(results.Select(_ => "---|")));
        builder.AppendLine("| wall ms (instrumented) | " + string.Join(" | ", results.Select(result => result.WallMs.ToString("N1"))) + " |");

        foreach (string fact in results.SelectMany(result => result.Facts.Keys).Distinct())
        {
            builder.AppendLine($"| fact: {fact} | " + string.Join(" | ", results.Select(result => result.Facts.TryGetValue(fact, out object? value) ? $"{value}" : "")) + " |");
        }

        foreach (string counter in results[0].Counters.Keys)
        {
            builder.AppendLine($"| {counter} | " + string.Join(" | ", results.Select(result => result.Counters[counter].ToString("#,0.#"))) + " |");
        }

        builder.AppendLine();
        builder.AppendLine("### Fix All rewrites per document (Sample.Project, BatchFixer Document scope)");
        builder.AppendLine();
        builder.AppendLine("| File | Diagnostics | Fix calls | AnalyzeTree calls |");
        builder.AppendLine("|---|---|---|---|");

        foreach (FixAllRow row in perDocument)
        {
            builder.AppendLine($"| {row.File} | {row.Diagnostics} | {row.FixCalls} | {row.AnalyzeTreeCalls} |");
        }

        builder.AppendLine();

        return builder.ToString();
    }
}

/// <summary>Named workloads shared by the counter pass and the profiler mode.</summary>
internal static class Workloads
{
    internal static IEnumerable<Counters.Workload> All(
        Engine engine,
        HarnessOptions options,
        List<Counters.FixAllRow>? perDocumentFixAll,
        Type? countersType,
        FieldInfo[]? counterFields
    )
    {
        // Built on first use, inside a warmup, so stress-only runs and profiles never pay for it.
        Lazy<SampleState> sample =
            new(
                () =>
                {
                    SampleProject project = SampleProject.Load(options.Repo, Path.GetDirectoryName(options.Out)!);
                    SampleScenarios.Prepared unformatted = SampleScenarios.Prepare(project.Original, project.UserDocuments);
                    SampleScenarios.Prepared formatted = Format(engine, project, unformatted);
                    (ImmutableDictionary<DocumentId, ImmutableArray<Diagnostic>> diagnostics, string key) = Diagnose(engine, unformatted);

                    return new SampleState(unformatted, formatted, key, new FixedDiagnosticProvider(diagnostics));
                }
            );

        yield return new(
            "sample analyze (formatted)",
            () => SampleScenarios.AnalyzeAll(engine, sample.Value.Formatted, CancellationToken.None, null),
            () => SampleScenarios.AnalyzeAll(engine, sample.Value.Formatted, CancellationToken.None, null)
        );

        yield return new(
            "sample analyze (unformatted)",
            () => SampleScenarios.AnalyzeAll(engine, sample.Value.Unformatted, CancellationToken.None, null),
            () => SampleScenarios.AnalyzeAll(engine, sample.Value.Unformatted, CancellationToken.None, null)
        );

        yield return new(
            "sample single fix",
            () => SampleScenarios.FixAll(engine, sample.Value.Unformatted, CancellationToken.None, null),
            () => SampleScenarios.FixAll(engine, sample.Value.Unformatted, CancellationToken.None, null)
        );

        yield return new(
            "sample Fix All (Document scope per file)",
            () => SampleScenarios.FixAllDocuments(engine, sample.Value.Unformatted, sample.Value.Key, sample.Value.Provider, CancellationToken.None, null),
            () => FixAllPerDocument(engine, sample.Value.Unformatted, sample.Value.Key, sample.Value.Provider, perDocumentFixAll, countersType, counterFields)
        );

        foreach (Counters.Workload workload in Stress("nested", 14, "Analyze"))
        {
            yield return workload;
        }

        foreach (Counters.Workload workload in Stress("collection", 8000, "Analyze"))
        {
            yield return workload;
        }

        foreach (Counters.Workload workload in Stress("methods", 500, "Analyze", "Fix"))
        {
            yield return workload;
        }

        foreach (Counters.Workload workload in Stress("fields", 100, "Fix", "FixAll"))
        {
            yield return workload;
        }

        foreach (Counters.Workload workload in Stress("binary", 400, "Analyze", "Fix"))
        {
            yield return workload;
        }

        IEnumerable<Counters.Workload> Stress(string @case, int size, params string[] ops)
        {
            foreach (string op in ops)
            {
                InMemoryDocument document = InMemoryDocument.Create(Fixtures.For(@case, size));
                StressScenarios.FixAllInput? fixAll = op == "FixAll" ? StressScenarios.PrepareFixAll(engine, document, op) : null;
                StressCase stressCase = StressScenarios.Cases.Single(candidate => candidate.Name == @case);

                yield return new(
                    $"{@case} {size} {op}",
                    () => StressScenarios.Warmup(engine, stressCase with { Ops = [op] }),
                    () => StressScenarios.RunOpOnce(engine, document, op, fixAll, CancellationToken.None).Facts
                );
            }
        }
    }

    private sealed record SampleState(
        SampleScenarios.Prepared Unformatted,
        SampleScenarios.Prepared Formatted,
        string Key,
        FixedDiagnosticProvider Provider
    );

    private static SampleScenarios.Prepared Format(Engine engine, SampleProject sample, SampleScenarios.Prepared unformatted)
    {
        Solution solution = unformatted.Project.Solution;

        foreach ((DocumentId id, _, SyntaxTree tree, var options) in unformatted.Documents)
        {
            SyntaxNode root = engine.Fix(tree, unformatted.Compilation, options, CancellationToken.None);

            if (!ReferenceEquals(root, tree.GetRoot()))
            {
                solution = solution.WithDocumentText(id, Microsoft.CodeAnalysis.Text.SourceText.From(root.ToFullString(), Encoding.UTF8));
            }
        }

        return SampleScenarios.Prepare(solution.GetProject(sample.ProjectId)!, sample.UserDocuments);
    }

    internal static (ImmutableDictionary<DocumentId, ImmutableArray<Diagnostic>> Diagnostics, string Key) Diagnose(
        Engine engine,
        SampleScenarios.Prepared prepared
    )
    {
        (ImmutableArray<Diagnostic> all, _) =
            engine.AnalyzeWithDriverAsync(prepared.Compilation, prepared.Project.AnalyzerOptions, CancellationToken.None).GetAwaiter().GetResult();

        ImmutableDictionary<DocumentId, ImmutableArray<Diagnostic>> byDocument =
            prepared.Documents
                .Select(document => (document.Id, Diagnostics: all.Where(diagnostic => diagnostic.Location.SourceTree == document.Tree).ToImmutableArray()))
                .Where(pair => pair.Diagnostics.Length > 0)
                .ToImmutableDictionary(pair => pair.Id, pair => pair.Diagnostics);

        Document first = prepared.Project.GetDocument(byDocument.Keys.First())!;
        string key = engine.GetEquivalenceKeyAsync(first, byDocument[first.Id][0], CancellationToken.None).GetAwaiter().GetResult()!;

        return (byDocument, key);
    }

    private static Dictionary<string, object?> FixAllPerDocument(
        Engine engine,
        SampleScenarios.Prepared prepared,
        string key,
        FixedDiagnosticProvider provider,
        List<Counters.FixAllRow>? rows,
        Type? countersType,
        FieldInfo[]? fields
    )
    {
        int diagnostics = 0;
        int files = 0;

        foreach ((DocumentId id, string name, _, _) in prepared.Documents)
        {
            Document document = prepared.Project.GetDocument(id)!;
            int count = provider.GetDocumentDiagnosticsAsync(document, CancellationToken.None).GetAwaiter().GetResult().Count();

            if (count == 0)
            {
                continue;
            }

            Dictionary<string, double>? before = fields is null ? null : Counters.Snapshot(fields);
            _ = engine.FixAllAsync(document, FixAllScope.Document, key, provider, CancellationToken.None).GetAwaiter().GetResult();
            Dictionary<string, double>? after = fields is null ? null : Counters.Snapshot(fields);

            if (rows is not null && before is not null && after is not null)
            {
                rows.Add(
                    new Counters.FixAllRow(
                        name,
                        count,
                        after["FixCalls"] - before["FixCalls"],
                        after["AnalyzeTreeCalls"] - before["AnalyzeTreeCalls"]
                    )
                );
            }

            diagnostics += count;
            files++;
        }

        return new() { ["filesFixed"] = files, ["diagnostics"] = diagnostics };
    }
}

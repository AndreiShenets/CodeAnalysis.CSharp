using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;

namespace PerfBaseline;

internal sealed record Workload(string Name, Action Warmup, Func<Dictionary<string, object?>> Run);

/// <summary>Named workloads shared by dotTrace and dotMemory profiler runs.</summary>
internal static class Workloads
{
    internal static IEnumerable<Workload> All(Engine engine, HarnessOptions options)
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
            () => SampleScenarios.FixAllDocuments(engine, sample.Value.Unformatted, sample.Value.Key, sample.Value.Provider, CancellationToken.None, null)
        );

        foreach (Workload workload in Stress("nested", 14, "Analyze"))
        {
            yield return workload;
        }

        foreach (Workload workload in Stress("collection", 8000, "Analyze"))
        {
            yield return workload;
        }

        foreach (Workload workload in Stress("methods", 500, "Analyze", "Fix"))
        {
            yield return workload;
        }

        foreach (Workload workload in Stress("fields", 100, "Fix", "FixAll"))
        {
            yield return workload;
        }

        foreach (Workload workload in Stress("binary", 400, "Analyze", "Fix"))
        {
            yield return workload;
        }

        IEnumerable<Workload> Stress(string @case, int size, params string[] ops)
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
}

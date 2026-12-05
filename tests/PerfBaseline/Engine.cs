using System.Collections.Immutable;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Diagnostics.Telemetry;
using Microsoft.CodeAnalysis.Text;

namespace PerfBaseline;

/// <summary>
/// The real shipped analyzer and code fix, reached through reflection because their types are internal and the
/// harness must not change src/ to get InternalsVisibleTo. Engine calls are the same static methods the analyzer
/// and fix provider call; host calls go through Roslyn's own drivers.
/// </summary>
internal sealed class Engine
{
    private const string AnalyzerAssemblyName = "AndreiShenets.CodeAnalysis.CSharp";
    private const string CodeFixesAssemblyName = "AndreiShenets.CodeAnalysis.CSharp.CodeFixes";

    private readonly Func<SyntaxNode, AnalyzerConfigOptions, SemanticModel, CancellationToken, TextSpan?, List<(SyntaxNode Owner, TextSpan ReportedSpan)>>
        _analyzeTree;

    private readonly Func<SyntaxNode, AnalyzerConfigOptions, SemanticModel, CancellationToken, SyntaxNode> _fix;

    private Engine(
        Assembly analyzerAssembly,
        Func<SyntaxNode, AnalyzerConfigOptions, SemanticModel, CancellationToken, TextSpan?, List<(SyntaxNode Owner, TextSpan ReportedSpan)>> analyzeTree,
        Func<SyntaxNode, AnalyzerConfigOptions, SemanticModel, CancellationToken, SyntaxNode> fix,
        DiagnosticAnalyzer analyzer,
        CodeFixProvider fixProvider
    )
    {
        AnalyzerAssembly = analyzerAssembly;
        _analyzeTree = analyzeTree;
        _fix = fix;
        Analyzer = analyzer;
        FixProvider = fixProvider;
    }

    internal Assembly AnalyzerAssembly { get; }

    internal DiagnosticAnalyzer Analyzer { get; }

    internal CodeFixProvider FixProvider { get; }

    internal static Engine Load()
    {
        Assembly analyzerAssembly = Assembly.Load(AnalyzerAssemblyName);
        Assembly codeFixesAssembly = Assembly.Load(CodeFixesAssemblyName);

        Type structuralHonesty =
            analyzerAssembly.GetType("AndreiShenets.CodeAnalysis.CSharp.StructuralHonesty", throwOnError: true)!;

        MethodInfo analyzeTree =
            structuralHonesty.GetMethod("AnalyzeTree", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("StructuralHonesty.AnalyzeTree not found");

        MethodInfo fix =
            structuralHonesty.GetMethod("Fix", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("StructuralHonesty.Fix not found");

        Type analyzerType =
            analyzerAssembly.GetType("AndreiShenets.CodeAnalysis.CSharp.StructuralHonestyAnalyzer", throwOnError: true)!;

        Type fixProviderType =
            codeFixesAssembly.GetType(
                "AndreiShenets.CodeAnalysis.CSharp.CodeFixes.StructuralHonestyFixProvider",
                throwOnError: true
            )!;

        return new Engine(
            analyzerAssembly,
            analyzeTree.CreateDelegate<Func<SyntaxNode, AnalyzerConfigOptions, SemanticModel, CancellationToken, TextSpan?, List<(SyntaxNode Owner, TextSpan ReportedSpan)>>>(),
            fix.CreateDelegate<Func<SyntaxNode, AnalyzerConfigOptions, SemanticModel, CancellationToken, SyntaxNode>>(),
            (DiagnosticAnalyzer)Activator.CreateInstance(analyzerType, nonPublic: true)!,
            (CodeFixProvider)Activator.CreateInstance(fixProviderType, nonPublic: true)!
        );
    }

    /// <summary>The analyzer's per-tree work: <c>StructuralHonesty.AnalyzeTree</c> without a filter span.</summary>
    internal int Analyze(SyntaxTree tree, Compilation compilation, AnalyzerConfigOptions options, CancellationToken token)
    {
        // A fresh model per call: the analyzer never reuses one across edits, and cached binding would hide cost.
        SemanticModel model = compilation.GetSemanticModel(tree);

        return _analyzeTree(tree.GetRoot(token), options, model, token, null).Count;
    }

    /// <summary>The code action's work: <c>StructuralHonesty.Fix</c> on the document root.</summary>
    internal SyntaxNode Fix(SyntaxTree tree, Compilation compilation, AnalyzerConfigOptions options, CancellationToken token)
    {
        SemanticModel model = compilation.GetSemanticModel(tree);
        SyntaxNode root = tree.GetRoot(token);

        return _fix(root, options, model, token);
    }

    /// <summary>Runs the analyzer through Roslyn's analyzer driver, as a build or dotnet format does.</summary>
    internal async Task<(ImmutableArray<Diagnostic> Diagnostics, TimeSpan AnalyzerExecutionTime)> AnalyzeWithDriverAsync(
        Compilation compilation,
        AnalyzerOptions analyzerOptions,
        CancellationToken token
    )
    {
        CompilationWithAnalyzers withAnalyzers =
            compilation.WithAnalyzers(
                [Analyzer],
                new CompilationWithAnalyzersOptions(
                    analyzerOptions,
                    onAnalyzerException: null,
                    concurrentAnalysis: true,
                    logAnalyzerExecutionTime: true
                )
            );

        ImmutableArray<Diagnostic> diagnostics = await withAnalyzers.GetAnalyzerDiagnosticsAsync(token);
        AnalyzerTelemetryInfo telemetry = await withAnalyzers.GetAnalyzerTelemetryInfoAsync(Analyzer, token);

        return (diagnostics, telemetry.ExecutionTime);
    }

    /// <summary>Returns the equivalence key the fix provider registers for a diagnostic.</summary>
    internal async Task<string?> GetEquivalenceKeyAsync(Document document, Diagnostic diagnostic, CancellationToken token)
    {
        List<CodeAction> actions = [];

        CodeFixContext context =
            new(
                document,
                diagnostic,
                (action, _) => actions.Add(action),
                token
            );

        await FixProvider.RegisterCodeFixesAsync(context);

        return actions.Count == 0 ? null : actions[0].EquivalenceKey;
    }

    /// <summary>Runs the provider's per-document Fix All provider and returns the changed solution.</summary>
    internal async Task<Solution> FixAllAsync(
        Document document,
        FixAllScope scope,
        string equivalenceKey,
        FixAllContext.DiagnosticProvider diagnostics,
        CancellationToken token
    )
    {
        FixAllProvider provider =
            FixProvider.GetFixAllProvider()
            ?? throw new InvalidOperationException("The fix provider has no Fix All provider");

        FixAllContext context =
            new(
                document,
                FixProvider,
                scope,
                equivalenceKey,
                FixProvider.FixableDiagnosticIds,
                diagnostics,
                token
            );

        CodeAction? action = await provider.GetFixAsync(context);

        if (action is null)
        {
            return document.Project.Solution;
        }

        ImmutableArray<CodeActionOperation> operations = await action.GetOperationsAsync(token);

        return operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
    }
}

/// <summary>Serves precomputed analyzer diagnostics to a Fix All context.</summary>
internal sealed class FixedDiagnosticProvider(IReadOnlyDictionary<DocumentId, ImmutableArray<Diagnostic>> byDocument)
    : FixAllContext.DiagnosticProvider
{
    public override Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(Document document, CancellationToken cancellationToken) =>
        Task.FromResult<IEnumerable<Diagnostic>>(
            byDocument.TryGetValue(document.Id, out ImmutableArray<Diagnostic> diagnostics) ? diagnostics : []
        );

    public override Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(Project project, CancellationToken cancellationToken) =>
        Task.FromResult<IEnumerable<Diagnostic>>([]);

    public override Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(Project project, CancellationToken cancellationToken) =>
        Task.FromResult<IEnumerable<Diagnostic>>(
            project.DocumentIds
                .Where(byDocument.ContainsKey)
                .SelectMany(id => byDocument[id])
                .ToArray()
        );
}

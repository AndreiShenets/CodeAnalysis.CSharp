using System.Collections.Immutable;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AndreiShenets.CodeAnalysis.CSharp;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class StructuralHonestyAnalyzer : DiagnosticAnalyzer
{
    private static readonly ImmutableArray<DiagnosticDescriptor> StaticSupportedDiagnostics =
        [DiagnosticRules.StructurallyHonestLayout];

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => StaticSupportedDiagnostics;

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(static context => AnalyzeTree(context));
    }

    /// <summary>
    /// Runs the fixer's normalization once for this tree and reports its causal edit components at original locations.
    /// Root traversal also reaches partial constructor definitions, without member-callback routing or owner replays.
    /// </summary>
    private static void AnalyzeTree(SyntaxTreeAnalysisContext context)
    {
        SyntaxNode root = context.Tree.GetRoot(context.CancellationToken);
        // Match the fixer's safety perimeter, including recovery artifacts outside supported constructs.
        if (root.ContainsDiagnostics)
        {
            return;
        }

        AnalyzerConfigOptions options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(context.Tree);
        foreach (Location location in root.Analyze(options, context.CancellationToken))
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticRules.StructurallyHonestLayout, location));
        }
    }
}

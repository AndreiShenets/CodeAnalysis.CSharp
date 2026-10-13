using System.Collections.Immutable;
using System.Threading;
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
    /// Reports the original locations of actual changed owners from one complete normalization pass.
    /// Whole-tree traversal also reaches partial constructor definitions and supported syntax inside unformatted hosts.
    /// </summary>
    /// <example>Reports both constructors, without diagnosing S:
    /// <code>
    /// struct S
    /// {
    ///     public
    /// S() { }
    ///     static
    /// S() { }
    /// }
    /// </code>
    /// When both constructor headers are already normalized, no diagnostic is reported.</example>
    private static void AnalyzeTree(SyntaxTreeAnalysisContext context)
    {
        CancellationToken cancellationToken = context.CancellationToken;
        SyntaxNode root = context.Tree.GetRoot(cancellationToken);

        // Match the fixer's safety perimeter: never normalize an unfinished document.
        if (root.ContainsDiagnostics)
        {
            return;
        }

        AnalyzerConfigOptions configOptions = context.Options.AnalyzerConfigOptionsProvider.GetOptions(context.Tree);
        foreach (Location location in root.Analyze(configOptions, cancellationToken))
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticRules.StructurallyHonestLayout, location));
        }
    }
}

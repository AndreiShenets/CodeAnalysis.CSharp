using System.Collections.Generic;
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
    /// Reports layout diagnostics at original node locations within FilterSpan.
    /// A changed owner stops its branch while sibling analysis continues.
    /// </summary>
    /// <example>
    /// For two independently overlong assembly lists on separate lines, reports each list. If their shared root
    /// also needs to separate them onto lines, reports the root instead.
    /// </example>
    private static void AnalyzeTree(SyntaxTreeAnalysisContext context)
    {
        SyntaxNode root = context.Tree.GetRoot(context.CancellationToken);
        AnalyzerConfigOptions options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(context.Tree);

        List<SyntaxNode> owners =
            root.AnalyzeTree(options, context.CancellationToken, context.FilterSpan);

        foreach (SyntaxNode owner in owners)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            context.ReportDiagnostic(
                Diagnostic.Create(DiagnosticRules.StructurallyHonestLayout, owner.GetLocation())
            );
        }
    }
}

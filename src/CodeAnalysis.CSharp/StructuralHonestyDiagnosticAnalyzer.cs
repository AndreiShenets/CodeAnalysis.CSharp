using System.Collections.Generic;
using System.Collections.Immutable;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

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
        context.RegisterSemanticModelAction(static context => AnalyzeTree(context));
    }

    /// <summary>
    /// Reports layout diagnostics at original node locations within FilterSpan.
    /// A changed owner stops its branch while sibling analysis continues. The semantic model only classifies
    /// static paths; locations map back to the analyzed tree by span.
    /// </summary>
    /// <example>
    /// For two independently overlong assembly lists on separate lines, reports each list. If their shared root
    /// also needs to separate them onto lines, reports the root instead.
    /// </example>
    private static void AnalyzeTree(SemanticModelAnalysisContext context)
    {
        SyntaxTree tree = context.SemanticModel.SyntaxTree;
        SyntaxNode root = tree.GetRoot(context.CancellationToken);

        AnalyzerConfigOptions options =
            context.Options
                .AnalyzerConfigOptionsProvider
                .GetOptions(tree);

        List<(SyntaxNode Owner, TextSpan ReportedSpan)> owners =
            root.AnalyzeTree(
                options,
                context.SemanticModel,
                context.CancellationToken,
                context.FilterSpan
            );

        foreach ((_, TextSpan span) in owners)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            context.ReportDiagnostic(
                Diagnostic.Create(
                    DiagnosticRules.StructurallyHonestLayout,
                    Location.Create(tree, span)
                )
            );
        }
    }
}

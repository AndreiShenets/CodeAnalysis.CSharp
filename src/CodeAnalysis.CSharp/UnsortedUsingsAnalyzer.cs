using System.Collections.Immutable;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using AndreiShenets.CodeAnalysis.CSharp.UsingDirectives;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AndreiShenets.CodeAnalysis.CSharp;

/// <summary>Reports each using list that is out of order or contains blank lines, once per list.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class UnsortedUsingsAnalyzer : DiagnosticAnalyzer
{
    private static readonly ImmutableArray<DiagnosticDescriptor> StaticSupportedDiagnostics =
        [DiagnosticRules.UnsortedUsings];

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => StaticSupportedDiagnostics;

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSyntaxNodeAction(
            static context => AnalyzeContainer(context),
            SyntaxKind.CompilationUnit,
            SyntaxKind.NamespaceDeclaration,
            SyntaxKind.FileScopedNamespaceDeclaration
        );
    }

    private static void AnalyzeContainer(SyntaxNodeAnalysisContext context)
    {
        UsingDirectiveSyntax? unsorted =
            context.Node
                .GetUsings()
                .FindFirstUnsorted();

        if (unsorted is not null)
        {
            context.ReportDiagnostic(
                Diagnostic.Create(
                    DiagnosticRules.UnsortedUsings,
                    unsorted.GetLocation()
                )
            );
        }
    }
}

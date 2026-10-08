using System.Collections.Immutable;
using System.Linq;
using System.Threading;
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

        context.RegisterSyntaxNodeAction(
            static f => AnalyzeNode(f),
            StructuralHonesty.SupportedKinds
        );
    }

    private static void AnalyzeNode(SyntaxNodeAnalysisContext context)
    {
        CancellationToken cancellationToken = context.CancellationToken;
        SyntaxNode node = context.Node;

        if (!node.IsSupportedNode())
        {
            return;
        }

        // The fixer rewrites the document root and excludes unfinished documents. Match that
        // safety perimeter even when this registered node has no recovery tokens of its own.
        if (node.SyntaxTree.GetRoot(cancellationToken).ContainsDiagnostics)
        {
            return;
        }

        AnalyzerConfigOptions configOptions = context.Options.AnalyzerConfigOptionsProvider.GetOptions(node.SyntaxTree);
        bool changesRequired = node.Analyze(configOptions, cancellationToken);

        if (!changesRequired)
        {
            return;
        }

        if (HasAbsorbingSupportedAncestor(node))
        {
            return;
        }

        TextSpan span = node.Span;

        bool absorbingDiagnosticExists =
            node.SyntaxTree.GetDiagnostics()
                .Any(
                    d =>
                        d.Id == DiagnosticRules.StructurallyHonestLayout.Id
                        && d.Location.SourceSpan.Contains(span)
                );

        if (absorbingDiagnosticExists)
        {
            return;
        }

        context.ReportDiagnostic(
            Diagnostic.Create(
                descriptor: DiagnosticRules.StructurallyHonestLayout,
                location: node.GetLocation()
            )
        );
    }

    private static bool HasAbsorbingSupportedAncestor(
        SyntaxNode node
    )
    {
        for (SyntaxNode? ancestor = node.Parent; ancestor is not null; ancestor = ancestor.Parent)
        {
            if (ancestor.IsSupportedNode())
            {
                return true;
            }
        }

        return false;
    }
}

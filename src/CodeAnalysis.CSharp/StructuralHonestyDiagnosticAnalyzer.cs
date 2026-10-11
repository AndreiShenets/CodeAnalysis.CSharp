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
            static context => AnalyzeNode(context),
            StructuralHonesty.SupportedKinds
        );
    }

    /// <summary>
    /// Uses the shared normalization core and reports on the outermost supported node requiring changes.
    /// Supported hosts absorb descendant diagnostics without granting their formatters ownership of child interiors.
    /// </summary>
    /// <example>
    /// Reports on class C, whose ordinary traversal discovers M's supported block:
    /// <code>
    /// class C
    /// {
    ///     void M() { return; }
    /// }
    /// </code>
    /// The method and block callbacks are absorbed by C; a canonical class and its children produce no diagnostic.
    /// </example>
    private static void AnalyzeNode(SyntaxNodeAnalysisContext context)
    {
        SyntaxNode node = context.Node;
        CancellationToken cancellationToken = context.CancellationToken;

        // Match the document-root fixer's safety perimeter, including malformed siblings.
        if (!node.IsSupportedNode()
            || node.SyntaxTree.GetRoot(cancellationToken).ContainsDiagnostics
            || node.HasSupportedAncestor())
        {
            return;
        }

        AnalyzerConfigOptions configOptions = context.Options.AnalyzerConfigOptionsProvider.GetOptions(node.SyntaxTree);
        if (!node.Analyze(configOptions, cancellationToken))
        {
            return;
        }

        TextSpan span = node.Span;
        bool absorbingDiagnosticExists =
            node.SyntaxTree.GetDiagnostics()
                .Any(d => d.Id == DiagnosticRules.StructurallyHonestLayout.Id && d.Location.SourceSpan.Contains(span));

        if (absorbingDiagnosticExists)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(DiagnosticRules.StructurallyHonestLayout, node.GetLocation()));
    }
}

using System.Collections.Immutable;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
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

        context.RegisterSyntaxNodeAction(
            static f => AnalyzeNode(f),
            StructuralHonesty.SupportedKinds
        );

        // Roslyn 5.9 omits partial constructor definitions from ConstructorDeclaration callbacks.
        // Route them through their containing types without making types supported formatting roots.
        // TODO: Recheck on Roslyn upgrades; remove this workaround when ordinary callbacks cover
        // both definitions and implementations, otherwise the same definition could be reported twice.
        context.RegisterSyntaxNodeAction(
            static context => AnalyzePartialConstructorDefinitions(context),
            SyntaxKind.ClassDeclaration, SyntaxKind.StructDeclaration, SyntaxKind.RecordDeclaration,
            SyntaxKind.RecordStructDeclaration, SyntaxKind.InterfaceDeclaration
        );
    }

    /// <summary>
    /// Routes partial constructor definitions omitted by Roslyn's member syntax callbacks into the same analysis core.
    /// Observes direct member identity only; containing-type and sibling layout are not formatter inputs.
    /// </summary>
    /// <example><code>
    /// partial class C
    /// {
    ///     public partial C(); // Routed here; Roslyn visits the implementation through the ordinary callback.
    ///     public partial C() { }
    /// }
    /// </code></example>
    private static void AnalyzePartialConstructorDefinitions(SyntaxNodeAnalysisContext context)
    {
        // Initialize registers this callback only for kinds whose nodes derive from TypeDeclarationSyntax.
        foreach (MemberDeclarationSyntax member in ((TypeDeclarationSyntax)context.Node).Members)
        {
            if (member is ConstructorDeclarationSyntax { Body: null, ExpressionBody: null } constructor
                && constructor.Modifiers.Any(SyntaxKind.PartialKeyword)
                && !constructor.Modifiers.Any(SyntaxKind.ExternKeyword)
            )
            {
                AnalyzeNode(context, constructor);
            }
        }
    }

    private static void AnalyzeNode(SyntaxNodeAnalysisContext context) => AnalyzeNode(context, context.Node);

    /// <summary>
    /// Analyzes the supplied supported node and reports at its location, which may differ from the callback's node.
    /// The callback supplies options, cancellation and reporting; composition does not change the reported owner.
    /// </summary>
    /// <remarks>
    /// Rejects unsupported kinds and syntax trees containing parser diagnostics, then uses the shared analysis core.
    /// Reports only when composed normalization changes this node's owned boundaries.
    /// Supported ancestors and descendants report their own violations independently.
    /// </remarks>
    /// <example>
    /// For this class, the containing-type callback supplies context.Node = class C and node = its partial defining constructor.
    /// Reports ASCA0001 on that constructor's span, from public through its semicolon, rather than on the class:
    /// <code>
    /// partial class C
    /// {
    ///     public partial C()
    ///         ;
    ///     public partial C() { }
    /// }
    /// </code>
    /// With the standalone semicolon at declaration indentation, that definition requires no diagnostic.
    /// A parameter-list-only violation reports on that list rather than on the constructor.
    /// </example>
    private static void AnalyzeNode(SyntaxNodeAnalysisContext context, SyntaxNode node)
    {
        CancellationToken cancellationToken = context.CancellationToken;

        // The fixer rewrites the document root and excludes unfinished documents. Match that
        // safety perimeter even when this registered node has no recovery tokens of its own.
        if (!node.IsSupportedNode() || node.SyntaxTree.GetRoot(cancellationToken).ContainsDiagnostics)
        {
            return;
        }

        AnalyzerConfigOptions configOptions = context.Options.AnalyzerConfigOptionsProvider.GetOptions(node.SyntaxTree);
        bool changesRequired = node.Analyze(configOptions, cancellationToken);

        if (!changesRequired)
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
}

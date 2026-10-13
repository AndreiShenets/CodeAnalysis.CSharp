using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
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
    /// The callback supplies options, cancellation and reporting; it does not extend the normalization scope.
    /// </summary>
    /// <remarks>
    /// Rejects unsupported kinds and syntax trees containing parser diagnostics, then uses the shared analysis core.
    /// Reports only when normalization would change this node or a supported descendant within its member boundary.
    /// A supported ancestor in the same member absorbs descendant diagnostics; an existing containing ASCA0001 tree diagnostic also
    /// suppresses reporting. Ancestor inspection selects diagnostic ownership only, not formatting context or edits.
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
    /// A parameter-list node inside the constructor is absorbed by the supported constructor ancestor.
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

    /// <summary>
    /// Finds supported diagnostic ownership without crossing a member declaration boundary.
    /// Unsupported members also form boundaries, leaving their supported descendants independently discoverable.
    /// </summary>
    /// <example>For a constructor in a supported struct:
    /// <code>
    /// struct S
    /// {
    ///     public S(int value) { }
    /// }
    /// </code>
    /// The parameter list returns true (owned by the constructor); the constructor returns false.
    /// A ref type inside an unsupported field also returns false rather than inheriting the struct's diagnostic.</example>
    private static bool HasAbsorbingSupportedAncestor(
        SyntaxNode node
    )
    {
        if (node is MemberDeclarationSyntax)
        {
            return false;
        }

        for (SyntaxNode? ancestor = node.Parent; ancestor is not null; ancestor = ancestor.Parent)
        {
            if (ancestor.IsSupportedNode())
            {
                return true;
            }

            if (ancestor is MemberDeclarationSyntax)
            {
                return false;
            }
        }

        return false;
    }
}

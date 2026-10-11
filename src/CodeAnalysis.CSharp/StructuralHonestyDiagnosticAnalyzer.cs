using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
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

        context.RegisterSyntaxNodeAction(
            static context => AnalyzeConstraintHeader(context),
            StructuralHonesty.ConstraintHeaderHostKinds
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
    /// Reports composed constraint-header changes at the host, excluding attributes, members and bodies from the location.
    /// Header children are absorbed separately; the complete syntax snapshot remains available for width measurement.
    /// </summary>
    /// <example>
    /// Reports one header diagnostic, from class through the final class constraint:
    /// <code><![CDATA[
    /// class C<T, U>
    ///     where T : class where U : class
    /// { }
    /// ]]></code>
    /// Fitting inline siblings after a single-line header produce no diagnostic:
    /// <code><![CDATA[
    /// class C<T, U> where T : class where U : class { }
    /// ]]></code>
    /// </example>
    private static void AnalyzeConstraintHeader(SyntaxNodeAnalysisContext context)
    {
        SyntaxNode host = context.Node;
        if (!host.HasConstraintHeader()
            || host.SyntaxTree.GetRoot(context.CancellationToken).ContainsDiagnostics
            || HasAbsorbingAncestor(host))
        {
            return;
        }

        AnalyzerConfigOptions options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(host.SyntaxTree);
        if (!host.CreateRewriter(options, context.CancellationToken).AnalyzeConstraintHeader(host))
        {
            return;
        }

        SyntaxNode lastClause = host.ChildNodes().OfType<TypeParameterConstraintClauseSyntax>().Last();
        TextSpan span = TextSpan.FromBounds(host.GetFirstHeaderToken().SpanStart, lastClause.Span.End);
        context.ReportDiagnostic(
            Diagnostic.Create(DiagnosticRules.StructurallyHonestLayout, Location.Create(host.SyntaxTree, span))
        );
    }

    /// <summary>
    /// Analyzes the supplied supported node and reports at its location, which may differ from the callback's node.
    /// The callback supplies options, cancellation and reporting; it does not extend the normalization scope.
    /// </summary>
    /// <remarks>
    /// Rejects unsupported kinds and syntax trees containing parser diagnostics, then uses the shared analysis core.
    /// Reports only when normalization would change this node or an independently supported descendant.
    /// A supported ancestor absorbs descendant diagnostics; a header-only host absorbs only its header children.
    /// An existing containing ASCA0001 tree diagnostic also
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
        if (!node.IsSupportedNode()
            || node.SyntaxTree.GetRoot(cancellationToken).ContainsDiagnostics
            || HasAbsorbingAncestor(node))
        {
            return;
        }

        AnalyzerConfigOptions configOptions = context.Options.AnalyzerConfigOptionsProvider.GetOptions(node.SyntaxTree);
        bool changesRequired = node.Analyze(configOptions, cancellationToken);

        if (!changesRequired)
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
    /// Selects diagnostic ownership without invoking ancestor formatting.
    /// Full formatting roots absorb all descendants; header-only hosts exclude direct members and bodies.
    /// </summary>
    /// <example>
    /// A constraint clause beneath class C's separately analyzed header returns true.
    /// A method in that class returns false unless another supported formatting root contains it.
    /// </example>
    private static bool HasAbsorbingAncestor(
        SyntaxNode node
    )
    {
        SyntaxNode component = node;
        for (SyntaxNode? ancestor = node.Parent; ancestor is not null; component = ancestor, ancestor = ancestor.Parent)
        {
            // Header analysis owns its composed children, not unrelated members or extension bodies.
            if (ancestor.IsSupportedNode()
                || (ancestor.HasConstraintHeader() && component is not MemberDeclarationSyntax and not BlockSyntax))
            {
                return true;
            }
        }

        return false;
    }
}

using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

public class TreeAnalysisTests
{
    [Test]
    public async Task Filtered_requests_on_the_same_snapshot_keep_independent_original_locations()
    {
        SyntaxTree tree =
            CSharpSyntaxTree.ParseText(
                """
                namespace First { struct A { } }

                namespace Second { struct B { } }
                """
            );

        CompilationUnitSyntax root = tree.GetCompilationUnitRoot();
        NamespaceDeclarationSyntax first = (NamespaceDeclarationSyntax)root.Members[0];
        NamespaceDeclarationSyntax second = (NamespaceDeclarationSyntax)root.Members[1];
        CompilationWithAnalyzers analysis = CreateAnalysis(tree);

        ImmutableArray<Diagnostic> secondDiagnostics =
            (
                await analysis.GetAnalysisResultAsync(
                    analysis.Compilation.GetSemanticModel(tree),
                    second.Name.Span,
                    CancellationToken.None
                )
            ).GetAllDiagnostics();

        ImmutableArray<Diagnostic> firstDiagnostics =
            (
                await analysis.GetAnalysisResultAsync(
                    analysis.Compilation.GetSemanticModel(tree),
                    first.Name.Span,
                    CancellationToken.None
                )
            ).GetAllDiagnostics();

        ImmutableArray<Diagnostic> allDiagnostics =
            (
                await analysis.GetAnalysisResultAsync(
                    analysis.Compilation.GetSemanticModel(tree),
                    filterSpan: null,
                    CancellationToken.None
                )
            ).GetAllDiagnostics();

        await Assert.That(secondDiagnostics.Length).IsEqualTo(1);

        await Assert.That(secondDiagnostics[0].Location.SourceSpan)
            .IsEqualTo(second.Span);

        await Assert.That(firstDiagnostics.Length).IsEqualTo(1);

        await Assert.That(firstDiagnostics[0].Location.SourceSpan)
            .IsEqualTo(first.Span);

        await Assert.That(allDiagnostics.Length).IsEqualTo(2);

        await Assert
            .That(allDiagnostics.All(diagnostic => diagnostic.Location.SourceTree == tree))
            .IsTrue();
    }

    [Test]
    public async Task Empty_filter_span_selects_intersecting_owner_but_clean_scope_reports_nothing()
    {
        SyntaxTree tree =
            CSharpSyntaxTree.ParseText(
                """
                namespace First { struct A { } }

                namespace Second
                {
                    struct B { }
                }
                """
            );

        CompilationUnitSyntax root = tree.GetCompilationUnitRoot();
        NamespaceDeclarationSyntax first = (NamespaceDeclarationSyntax)root.Members[0];
        NamespaceDeclarationSyntax second = (NamespaceDeclarationSyntax)root.Members[1];
        CompilationWithAnalyzers analysis = CreateAnalysis(tree);

        ImmutableArray<Diagnostic> cursorDiagnostics =
            (
                await analysis.GetAnalysisResultAsync(
                    analysis.Compilation.GetSemanticModel(tree),
                    new TextSpan(first.Name.SpanStart, 0),
                    CancellationToken.None
                )
            )
            .GetAllDiagnostics();

        ImmutableArray<Diagnostic> cleanScopeDiagnostics =
            (
                await analysis.GetAnalysisResultAsync(
                    analysis.Compilation.GetSemanticModel(tree),
                    second.Name.Span,
                    CancellationToken.None
                )
            ).GetAllDiagnostics();

        await Assert.That(cursorDiagnostics.Length).IsEqualTo(1);

        await Assert.That(cursorDiagnostics[0].Location.SourceSpan)
            .IsEqualTo(first.Span);

        await Assert.That(cleanScopeDiagnostics.Length)
            .IsEqualTo(0);
    }

    [Test]
    public async Task Filtered_request_reports_changed_ancestor_without_analyzing_descendants()
    {
        SyntaxTree tree =
            CSharpSyntaxTree.ParseText(
                """
                namespace Outer
                { namespace First { struct A { } }
                    namespace Second { struct B { } }
                }
                """
            );

        NamespaceDeclarationSyntax outer = (NamespaceDeclarationSyntax)tree.GetCompilationUnitRoot().Members[0];
        NamespaceDeclarationSyntax inner = (NamespaceDeclarationSyntax)outer.Members[1];
        CompilationWithAnalyzers analysis = CreateAnalysis(tree);

        ImmutableArray<Diagnostic> diagnostics =
            (
                await analysis.GetAnalysisResultAsync(
                    analysis.Compilation.GetSemanticModel(tree),
                    inner.Name.Span,
                    CancellationToken.None
                )
            )
            .GetAllDiagnostics();

        await Assert.That(diagnostics.Length).IsEqualTo(1);

        await Assert.That(diagnostics[0].Location.SourceSpan)
            .IsEqualTo(outer.Span);
    }

    private static CompilationWithAnalyzers CreateAnalysis(SyntaxTree tree)
    {
        CSharpCompilation compilation =
            CSharpCompilation.Create(
                "TreeAnalysis",
                [tree],
                [
                    MetadataReference.CreateFromFile(typeof(object).Assembly.Location)
                ],
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
            );

        AnalyzerOptions options = new([]);

        return compilation.WithAnalyzers([new StructuralHonestyAnalyzer()], options);
    }
}

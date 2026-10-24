using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RecordDeclaration;

public class DiscoveryTests
{
    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Diagnostic,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Diagnostic_for_child_violation_in_explicit_record_class() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [|record class C<T>
                where T : class,
            new();|]
            """
        );

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Diagnostic,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Diagnostic_for_nested_record_section() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓record Outer
            {
                record Inner<T>
            where T : class;
            }↑
            """
        );

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_parent_only_single_clause_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record C<T>
                where T : class;↑
                """,
                """
                record C<T>
                    where T : class;
                """
            );
}

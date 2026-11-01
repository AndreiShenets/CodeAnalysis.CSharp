using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.ClassDeclaration;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(TypeParameterSyntax),
        typeof(TypeParameterListSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_attributed_type_parameter_reconciles_list_and_class_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<[A]
                T> where T : class;↑

                class AAttribute : System.Attribute;
                """,
                """
                class C<
                    [A]
                    T
                >
                    where T : class;

                class AAttribute : System.Attribute;
                """
            );

    [Test]
    [TestArea(
        typeof(MemberDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.Literal
    )]
    public Task Fix_member_starts_preserve_field_and_property_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                string text = @"first
                  literal";

                string P =>
                  text;
                }↑
                """,
                """
                class C
                {
                    string text = @"first
                  literal";

                    string P =>
                  text;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant
    )]
    public Task Fix_method_body_reports_method_beneath_unchanged_class() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() { return; }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        return;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(FileScopedNamespaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_file_local_partial_class_section_in_file_scoped_namespace() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                namespace N;

                ↓file partial class C<T>
                where T : class;↑

                file partial class C<T>;
                """,
                """
                namespace N;

                file partial class C<T>
                    where T : class;

                file partial class C<T>;
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_nested_continued_name_and_constraints_use_structural_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class Outer
                {
                    ↓public class
                    C<T, U>
                    where T : class
                    where U : class;↑
                }
                """,
                """
                class Outer
                {
                    public class
                        C<T, U>
                            where T : class
                            where U : class;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_compact_attribute_sequence_on_compact_class() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [System.Obsolete][System.CLSCompliant(false)] class C<T> where T : class { }
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Literal
    )]
    public Task Fix_attribute_interior_composition_does_not_make_class_header_multiline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete(
                "unchanged")]↑
                class C<T> where T : class { }
                """,
                """
                [
                    System.Obsolete(
                "unchanged")
                ]
                class C<T> where T : class { }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_clause_interior_reports_clause_beneath_unchanged_class() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C<T>
                    ↓where T
                    : class,
                    new()↑;
                """,
                """
                class C<T>
                    where T
                        : class,
                        new();
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_section_expansion_splits_whole_attribute_sequence_without_expanding_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)] class C<T, U, V> where T : class where U : class where V : class;↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                class C<T, U, V>
                    where T : class
                    where U : class
                    where V : class;
                """
            );
}

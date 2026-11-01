using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.StructDeclaration;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_for_readonly_primary_constructor_interface_and_preformatted_members() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IMarker { }

            readonly struct S<T>(T value) : IMarker where T : class
            {
                public T Value => value;

                void M()
                {
                    return;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberDeclarationSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.Literal
    )]
    public Task Fix_member_starts_preserve_child_interiors_and_insert_multiline_member_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S
                {
                string text;
                void M()
                    { }
                string P => text ?? "literal";
                }↑
                """,
                """
                struct S
                {
                    string text;

                    void M()
                    { }

                    string P => text ?? "literal";
                }
                """
            );

    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
        typeof(FileScopedNamespaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_file_local_partial_readonly_struct_section_in_file_scoped_namespace() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                namespace N;

                ↓file readonly partial struct S<T>
                where T : class;↑

                file readonly partial struct S<T>;
                """,
                """
                namespace N;

                file readonly partial struct S<T>
                    where T : class;

                file readonly partial struct S<T>;
                """
            );

    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
        typeof(StructDeclarationSyntax),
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
                struct Outer
                {
                    ↓public readonly ref struct
                    S<T, U>
                    where T : class
                    where U : class;↑
                }
                """,
                """
                struct Outer
                {
                    public readonly ref struct
                        S<T, U>
                            where T : class
                            where U : class;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_compact_attribute_sequence_on_compact_struct() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [System.Obsolete][System.CLSCompliant(false)] struct S<T> where T : class { }
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Literal
    )]
    public Task No_diagnostic_multiline_attribute_does_not_expand_struct_header() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [
                System.Obsolete("unchanged")
            ]
            struct S<T> where T : class { }
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(StructDeclarationSyntax),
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
                ↓[System.Obsolete][System.CLSCompliant(false)] struct S<T, U, V> where T : class where U : class where V : class;↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                struct S<T, U, V>
                    where T : class
                    where U : class
                    where V : class;
                """
            );

    [Test]
    [TestArea(
        typeof(ConstructorDeclarationSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Diagnostic,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    [Skip(
        "Re-enable when ConstructorDeclaration migration supports partial-constructor definition diagnostics in structs: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/272"
    )]
    public Task Diagnostic_for_partial_constructor_definition_in_struct() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓partial struct S
            {
                public partial S()
                    ;
                public partial S() { }
            }↑
            """
        );

    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    [Skip(
        "Re-enable when MethodDeclaration migration supports one-fix nested-struct/member interior composition: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/273"
    )]
    public Task Fix_nested_struct_and_method_formatting_compose_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct Outer<T> where T : class
                {
                    struct Inner<U>
                where U : class
                    {
                        void M() { return; }
                    }
                }↑
                """,
                """
                struct Outer<T> where T : class
                {
                    struct Inner<U>
                        where U : class
                    {
                        void M()
                        {
                            return;
                        }
                    }
                }
                """
            );
}

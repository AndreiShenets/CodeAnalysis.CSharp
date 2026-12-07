using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InterfaceDeclaration;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(InterfaceDeclarationSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_nested_continued_name_rebases_base_and_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface Outer
                {
                    ↓public interface
                    Inner<T, U> : System.IDisposable
                    where T : class
                    where U : class { }↑
                }
                """,
                """
                interface Outer
                {
                    public interface
                        Inner<T, U>
                            : System.IDisposable
                            where T : class
                            where U : class
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(InterfaceDeclarationSyntax),
            typeof(FileScopedNamespaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_file_local_partial_interface_in_file_scoped_namespace() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                namespace N;

                ↓file partial interface I<T>
                where T : class;↑

                file partial interface I<T>;
                """,
                """
                namespace N;

                file partial interface I<T>
                    where T : class;

                file partial interface I<T>;
                """
            );

    [Test]
    [
        TestArea(
            typeof(MemberDeclarationSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia =
                TriviaKind.LineComment
                | TriviaKind.Documentation
                | TriviaKind.Literal,
            Gaps = Gap.NoBlankLines
        )
    ]
    public Task Fix_member_starts_insert_required_gaps_and_preserve_child_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓interface I
                {
                void A();
                void B()
                    { } // trailing
                /// <summary>Exact documentation.</summary>
                string P => "literal";
                class Nested;
                int Q { get; }


                void C();
                }↑
                """,
                """
                interface I
                {
                    void A();

                    void B()
                    { } // trailing

                    /// <summary>Exact documentation.</summary>
                    string P => "literal";

                    class Nested;

                    int Q { get; }


                    void C();
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_attribute_sequence_and_spacing_within_threshold() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System;

            [Obsolete][CLSCompliant(false)] interface I { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_when_multiline_attribute_is_outside_header_span() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [
                System.Obsolete("unchanged")
            ]
            interface I<T> where T : class { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_body_expansion_separates_attribute_sequence_without_changing_list_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)] interface I { void M(); }↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                interface I
                {
                    void M();
                }
                """
            );
}

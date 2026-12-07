using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ClassDeclaration;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(MemberDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia =
                TriviaKind.Literal
                | TriviaKind.Documentation
                | TriviaKind.LineComment,
            Gaps = Gap.NoBlankLines
        )
    ]
    public Task Fix_member_starts_preserve_child_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓class C
                {
                string text = "literal";
                void M()
                    { } // trailing
                // property
                /// <summary>Preserved documentation.</summary>
                [System.Obsolete] string P => text;


                int other;
                }↑
                """,
                """
                class C
                {
                    string text = "literal";

                    void M()
                    { } // trailing

                    // property
                    /// <summary>Preserved documentation.</summary>
                    [System.Obsolete] string P => text;


                    int other;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
            typeof(FileScopedNamespaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_file_local_partial_class_section_in_file_scoped_namespace() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_nested_continued_name_and_constraints_use_structural_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_attribute_sequence_within_threshold() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System;

            [Obsolete][Serializable] class C<T> { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_multiline_attribute_does_not_expand_class_header() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [
                System.Obsolete("unchanged")
            ]
            class C<T> where T : class { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_section_expansion_splits_whole_attribute_sequence_without_expanding_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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

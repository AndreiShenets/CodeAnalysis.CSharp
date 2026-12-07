using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.UnionDeclaration;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_readonly_case_types_interface_and_preformatted_members() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IMarker { }

            readonly union U<T>(T, int) : IMarker
                where T : class
            {
                public int Kind => 0;

                void M()
                {
                    return;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.NoBlankLines
        )
    ]
    public Task No_diagnostic_for_adjacent_single_line_unions_without_gap() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            union A(int, string);
            union B(int, long);
            """
        );

    [Test]
    [
        TestArea(
            typeof(MemberDeclarationSyntax),
            typeof(UnionDeclarationSyntax),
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
    public Task Fix_member_starts_preserve_child_interiors_and_insert_multiline_member_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓union U(int, string)
                {
                static string text;
                void M()
                    { } // trailing
                /// <summary>Exact documentation.</summary>
                [System.Obsolete] string P => text ?? "literal";


                static int other;
                }↑
                """,
                """
                union U(int, string)
                {
                    static string text;

                    void M()
                    { } // trailing

                    /// <summary>Exact documentation.</summary>
                    [System.Obsolete] string P => text ?? "literal";


                    static int other;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
            typeof(FileScopedNamespaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_file_local_partial_readonly_union_section_in_file_scoped_namespace() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                namespace N;

                ↓file readonly partial union U<T>
                where T : class;↑

                file readonly partial union U<T>(T, int);
                """,
                """
                namespace N;

                file readonly partial union U<T>
                    where T : class;

                file readonly partial union U<T>(T, int);
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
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
                    ↓public readonly union
                    U<T, V>(T, V)
                    where T : class
                    where V : class;↑
                }
                """,
                """
                class Outer
                {
                    public readonly union
                        U<T, V>(T, V)
                            where T : class
                            where V : class;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(UnionDeclarationSyntax),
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

            [Obsolete][Serializable] union U(int, string);
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(UnionDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_multiline_attribute_does_not_expand_union_header() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [
                System.Obsolete("unchanged")
            ]
            union U<T>(T, int) where T : class { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(UnionDeclarationSyntax),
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
                ↓[System.Obsolete][System.CLSCompliant(false)] union U<T, V, W>(T, V, W) where T : class where V : class where W : class;↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                union U<T, V, W>(T, V, W)
                    where T : class
                    where V : class
                    where W : class;
                """
            );
}

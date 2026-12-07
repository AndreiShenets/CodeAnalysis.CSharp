using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RecordDeclaration;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_aligned_nested_section() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            record Outer
            {
                record class C<T, U>
                    where T : class
                    where U : class, new()
                { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task No_diagnostic_for_preformatted_targeted_positional_attributes() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            record C([property: A][field: A][param: A] int Value);

            class AAttribute : System.Attribute;
            """
        );

    [Test]
    [
        TestArea(
            typeof(MemberDeclarationSyntax),
            typeof(RecordDeclarationSyntax),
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
    public Task Fix_member_starts_insert_required_gaps_and_preserve_child_interiors_and_authored_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓record C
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
                record C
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
            typeof(RecordDeclarationSyntax),
            typeof(FileScopedNamespaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_file_local_partial_record_section_in_file_scoped_namespace() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                namespace N;

                ↓file partial record class C<T>
                where T : class;↑

                file partial record C<T>;
                """,
                """
                namespace N;

                file partial record class C<T>
                    where T : class;

                file partial record C<T>;
                """
            );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(RecordDeclarationSyntax),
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
                namespace N
                {
                    record Outer
                    {
                        ↓public readonly record struct
                        C<T, U>
                        where T : class
                        where U : struct;↑
                    }
                }
                """,
                """
                namespace N
                {
                    record Outer
                    {
                        public readonly record struct
                            C<T, U>
                                where T : class
                                where U : struct;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(RecordDeclarationSyntax),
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

            [Obsolete][Serializable] record C<T> { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_multiline_attribute_does_not_expand_record_header() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [
                System.Obsolete("unchanged")
            ]
            record struct C<T>(T Value) where T : class { };
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_section_expansion_splits_attribute_sequence_without_expanding_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)] record C<T, U, V> where T : class where U : class where V : class;↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                record C<T, U, V>
                    where T : class
                    where U : class
                    where V : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Documentation
        )
    ]
    public Task No_diagnostic_for_documentation_and_authored_declaration_gaps() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            /// <summary>
            /// Retained documentation.
            /// </summary>
            [System.Obsolete]
            public record R<T> where T : class;


            record S;
            """
        );
}

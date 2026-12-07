using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.StructDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(StructDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_primary_parameter_join_removes_header_multiline_trigger() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓struct S<T>
                    (int value) where T : class;↑
                """,
                """
                struct S<T>(int value) where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(StructDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_protected_primary_parameter_opener_uses_flat_header_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓struct
                    S<T> // primary parameters
                (int value) where T : class;↑
                """,
                """
                struct
                    S<T> // primary parameters
                    (int value)
                        where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(StructDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_whitespace_only_type_parameter_opener_break_joins_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓struct
                    S
                <[A] T, U> where T : class where U : class;↑

                class AAttribute : System.Attribute;
                """,
                """
                struct
                    S<[A] T, U>
                        where T : class
                        where U : class;

                class AAttribute : System.Attribute;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(StructDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_section_preserves_canonical_trailing_colon_interface_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface IFirst { }
                interface ISecond { }

                ↓struct S<T>() :
                    IFirst,
                    ISecond where T : class;↑
                """,
                """
                interface IFirst { }
                interface ISecond { }

                struct S<T>() :
                    IFirst,
                    ISecond
                    where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(StructDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_interface_placement_preserves_generic_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface IGeneric<T, U> { }
                interface IMarker { }

                ↓struct S<T>(int value) : IGeneric<T, int>,
                    IMarker where T : class;↑
                """,
                """
                interface IGeneric<T, U> { }
                interface IMarker { }

                struct S<T>(int value)
                    : IGeneric<T, int>,
                        IMarker
                    where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_multiline_clause_alone_expands_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓struct S<T> where T
                        : class;↑
                """,
                """
                struct S<T>
                    where T
                        : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_fitting_inline_sections_and_compact_forms() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IFirst { }

            struct S<T> : IFirst where T : class, new() { }
            struct R<T, U> where T : class where U : struct;
            ref struct F { }
            readonly ref struct RF;
            struct B : IFirst;
            """
        );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_single_clause_start_through_struct_host() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓struct S<T>
                where T : class
                { }↑
                """,
                """
                struct S<T>
                    where T : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_three_fitting_clauses_as_one_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓struct S<T, U, V> where T : class where U : struct where V : class;↑
                """,
                """
                struct S<T, U, V>
                    where T : class
                    where U : struct
                    where V : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_mixed_clause_starts_expand_the_whole_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓struct S<T, U> where T : class
                    where U : struct;↑
                """,
                """
                struct S<T, U>
                    where T : class
                    where U : struct;
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(StructDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_interface_and_section_after_canonical_primary_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface IMarker { }

                ↓[System.Obsolete][System.Serializable] readonly struct S<T>(
                    int first,
                    int second
                ) : IMarker where T : class;↑
                """,
                """
                interface IMarker { }

                [System.Obsolete]
                [System.Serializable]
                readonly struct S<T>(
                    int first,
                    int second
                )
                    : IMarker
                    where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(StructDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task Fix_sibling_starts_and_guarding_comment_use_section_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓struct S<T, U, V>
                    where T : class, new() where U : class, new()
                /* sibling
                  explanation */ where V : class
                { }↑
                """,
                """
                struct S<T, U, V>
                    where T : class, new()
                    where U : class, new()
                    /* sibling
                      explanation */
                    where V : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(StructDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_section_after_canonical_type_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓struct S<
                    T,
                    U
                > where T : class where U : class;↑
                """,
                """
                struct S<
                    T,
                    U
                >
                    where T : class
                    where U : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_readonly_ref_prefix_and_standalone_terminator_use_structural_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓public readonly ref
                struct S<T> where T : class { }
                    ;↑
                """,
                """
                public readonly ref
                    struct S<T>
                        where T : class
                { }
                ;
                """
            );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_member_bearing_body_and_inline_post_brace_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓struct Pair { public int First; public int Second; };↑
                """,
                """
                struct Pair
                {
                    public int First;
                    public int Second;
                };
                """
            );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_empty_multiline_body_removes_structural_gaps_without_collapsing_braces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓struct S

                  {


                  }↑
                """,
                """
                struct S
                {
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Trivia =
                TriviaKind.LineComment
                | TriviaKind.MultilineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_comment_only_body_places_closer_at_declaration_and_comments_at_member_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓struct S { // opener

                /* body
                  exact */

                  }↑
                """,
                """
                struct S
                { // opener
                    /* body
                      exact */
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(StructDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            ExplicitUniqueAttribute = "Empty-interior join precedes host classification"
        )
    ]
    public Task Fix_empty_primary_parameter_join_precedes_attribute_section_and_body_classification() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                using System;

                [Obsolete] struct D<T>↓(
                )↑ where T : class { }
                """,
                """
                using System;

                [Obsolete] struct D<T>() where T : class { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_attributes_header_and_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.SerializableAttribute;

            interface I<T> { }

            ↓[A]	[B]  readonly  partial  struct  A1  ;↑

            ↓struct  S 	<T>  (T x)  : I<T>  where T : class  { 	 }  ;↑

            ↓readonly 	ref  struct  R  ;↑

            ↓struct G<T, U> where T : I<T> 	where U : class;↑
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.SerializableAttribute;

            interface I<T> { }

            [A][B] readonly partial struct A1;

            struct S<T>(T x) : I<T> where T : class { };

            readonly ref struct R;

            struct G<T, U> where T : I<T> where U : class;
            """
        );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_around_attributes_base_list_constraints_and_braces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;

            interface I<T> { }

            ↓[A]struct A1;↑

            ↓struct S<T>(int value): I<T>where T : class{}↑

            ↓struct G<T, U> where T : I<T>where U : class;↑
            """,
            """
            using A = System.ObsoleteAttribute;

            interface I<T> { }

            [A] struct A1;

            struct S<T>(int value) : I<T> where T : class { }

            struct G<T, U> where T : I<T> where U : class;
            """
        );

    [Test]
    [
        TestArea(
            typeof(StructDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_base_type_break_keeps_base_list_on_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓struct S<T>(T x) : System.IEquatable
                    <T> where T : class
                {
                    public bool Equals(T? o) => false;
                }↑
                """,
                """
                struct S<T>(T x) : System.IEquatable<T>
                    where T : class
                {
                    public bool Equals(T? o) => false;
                }
                """
            );
}

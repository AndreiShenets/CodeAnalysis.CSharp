using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ClassDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(ClassDeclarationSyntax),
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
                ↓class C<T>
                    (int value) where T : class;↑
                """,
                """
                class C<T>(int value) where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(ClassDeclarationSyntax),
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
                ↓class
                    C<T> // primary parameters
                (int value) where T : class;↑
                """,
                """
                class
                    C<T> // primary parameters
                    (int value)
                        where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(ClassDeclarationSyntax),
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
                ↓class
                    C
                <[A] T, U> where T : class where U : class;↑

                class AAttribute : System.Attribute;
                """,
                """
                class
                    C<[A] T, U>
                        where T : class
                        where U : class;

                class AAttribute : System.Attribute;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_section_preserves_canonical_trailing_colon_base_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class B(int value);

                interface IMarker { }

                ↓class C<T>() :
                    B(1),
                    IMarker where T : class;↑
                """,
                """
                class B(int value);

                interface IMarker { }

                class C<T>() :
                    B(1),
                    IMarker
                    where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_base_placement_preserves_generic_and_argument_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class B<T, U>(int value);

                interface IMarker { }

                ↓class C<T>(int value) : B<T, int>(value),
                    IMarker where T : class;↑
                """,
                """
                class B<T, U>(int value);

                interface IMarker { }

                class C<T>(int value)
                    : B<T, int>(value),
                        IMarker
                    where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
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
                ↓class C<T> where T
                        : class;↑
                """,
                """
                class C<T>
                    where T
                        : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_section_after_canonical_base_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓class C<T>
                    : System.Collections.Generic.List<T>
                where T : class;↑
                """,
                """
                class C<T>
                    : System.Collections.Generic.List<T>
                    where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_fitting_inline_sections() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IFirst { }

            class C<T> : IFirst where T : class, new() { }

            class D<T, U> where T : class where U : struct { }

            class E { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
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
            class Outer
            {
                class C<T, U>
                    where T : class
                    where U : class, new()
                { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_single_clause_start_through_class_host() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓class C<T>
                where T : class
                { }↑
                """,
                """
                class C<T>
                    where T : class
                { }
                """
            );

    // A bodyless declaration isolates section placement from braced-body placement.
    [Test]
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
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
                ↓class C<T, U, V> where T : class where U : class where V : class;↑
                """,
                """
                class C<T, U, V>
                    where T : class
                    where U : class
                    where V : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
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
                ↓class C<T, U> where T : class
                    where U : class;↑
                """,
                """
                class C<T, U>
                    where T : class
                    where U : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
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
                ↓class C<T, U, V>
                    where T : class, new() where U : class, new()
                /* sibling
                  explanation */ where V : class
                { }↑
                """,
                """
                class C<T, U, V>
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
            typeof(BaseListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_base_and_section_after_canonical_primary_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class B(int value);

                ↓[System.Obsolete][System.Serializable] class C<T>(
                    int first,
                    int second
                ) : B(first) where T : class;↑
                """,
                """
                class B(int value);

                [System.Obsolete]
                [System.Serializable]
                class C<T>(
                    int first,
                    int second
                )
                    : B(first)
                    where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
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
                ↓class C<
                    T,
                    U
                > where T : class where U : class;↑
                """,
                """
                class C<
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
            typeof(ClassDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_public_partial_prefix_and_standalone_terminator_use_structural_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓public partial
                class C<T> where T : class { }
                    ;↑
                """,
                """
                public partial
                    class C<T>
                        where T : class
                { }
                ;
                """
            );

    [Test]
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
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
                ↓class Pair { public int First; public int Second; };↑
                """,
                """
                class Pair
                {
                    public int First;
                    public int Second;
                };
                """
            );

    [Test]
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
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
                ↓class C

                  {


                  }↑
                """,
                """
                class C
                {
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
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
                ↓class C { // opener

                /* body
                  exact */

                  }↑
                """,
                """
                class C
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
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            ExplicitUniqueAttribute = "Empty-interior join precedes host classification"
        )
    ]
    public Task Fix_empty_primary_parameter_join_precedes_attribute_base_section_and_body_classification() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                using System;

                [A] class D<T>↓(
                )↑ : Object where T : class { }

                class AAttribute : Attribute;
                """,
                """
                using System;

                [A] class D<T>() : Object where T : class { }

                class AAttribute : Attribute;
                """
            );

    [Test]
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_missing_whitespace_at_header_and_body_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            interface I<T> { }

            ↓public class C<T>(int x): I<T>where T : class
            {}↑

            ↓[A]class D{}↑
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            interface I<T> { }

            public class C<T>(int x) : I<T> where T : class
            { }

            [A] class D { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_header_and_body_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            interface I { }

            ↓public  sealed  class  C  <T, U>  (int x)  : I
                where T : class
                where U : struct
            {  }  ;↑

            ↓[A] 	[B(true)]  class D  ;↑
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            interface I { }

            public sealed class C<T, U>(int x) : I
                where T : class
                where U : struct
            { };

            [A][B(true)] class D;
            """
        );

    [Test]
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joinable_unary_break_adds_no_blank_line_between_members() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int A = ↓-
                    1↑;
                int B = 2;
            }
            """,
            """
            class C
            {
                int A = -1;
                int B = 2;
            }
            """
        );
}

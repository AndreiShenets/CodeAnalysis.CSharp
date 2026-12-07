using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.UnionDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(UnionDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_case_type_join_removes_header_multiline_trigger() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓union U<T>
                    (T, int) where T : class;↑
                """,
                """
                union U<T>(T, int) where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(UnionDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_protected_case_type_opener_uses_flat_header_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓union
                    U<T> // case types
                (T, int) where T : class;↑
                """,
                """
                union
                    U<T> // case types
                    (T, int)
                        where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(UnionDeclarationSyntax),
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
                ↓union
                    U
                <[A] T, V>(T, V) where T : class where V : class;↑

                class AAttribute : System.Attribute;
                """,
                """
                union
                    U<[A] T, V>(T, V)
                        where T : class
                        where V : class;

                class AAttribute : System.Attribute;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(UnionDeclarationSyntax),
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

                ↓union U<T>(T, int) :
                    IFirst,
                    ISecond where T : class;↑
                """,
                """
                interface IFirst { }
                interface ISecond { }

                union U<T>(T, int) :
                    IFirst,
                    ISecond
                    where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(UnionDeclarationSyntax),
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

                ↓union U<T>(T, int) : IGeneric<T, int>,
                    IMarker where T : class;↑
                """,
                """
                interface IGeneric<T, U> { }
                interface IMarker { }

                union U<T>(T, int)
                    : IGeneric<T, int>,
                        IMarker
                    where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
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
                ↓union U<T>(T, int) where T
                        : class;↑
                """,
                """
                union U<T>(T, int)
                    where T
                        : class;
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
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_fitting_inline_sections_and_compact_forms() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IFirst { }

            union U<T>(T) : IFirst where T : class, new() { }
            union R<T, V>(T) where T : class where V : struct;
            public readonly partial union P(int, string);
            partial union P { }
            union B(int) : IFirst;
            public partial union G<T> where T : class { }
            public partial union G<T>(T, string);
            public partial union H<T> : IFirst { }
            public partial union H<T>(T, string);
            public partial union J<T> { }
            public partial union J<T>(T, string);
            """
        );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_single_clause_start_through_union_host() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓union U<T>(T, int)
                where T : class
                { }↑
                """,
                """
                union U<T>(T, int)
                    where T : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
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
                ↓union U<T, V, W>(T, V, W) where T : class where V : struct where W : class;↑
                """,
                """
                union U<T, V, W>(T, V, W)
                    where T : class
                    where V : struct
                    where W : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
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
                ↓union U<T, V>(T, V) where T : class
                    where V : struct;↑
                """,
                """
                union U<T, V>(T, V)
                    where T : class
                    where V : struct;
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(UnionDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_interface_and_section_after_canonical_case_types() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface IMarker { }

                ↓[System.Obsolete][System.Serializable] readonly union U<T>(
                    T,
                    int
                ) : IMarker where T : class;↑
                """,
                """
                interface IMarker { }

                [System.Obsolete]
                [System.Serializable]
                readonly union U<T>(
                    T,
                    int
                )
                    : IMarker
                    where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(UnionDeclarationSyntax),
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
                ↓union U<T, V, W>(T, V, W)
                    where T : class, new() where V : class, new()
                /* sibling
                  explanation */ where W : class
                { }↑
                """,
                """
                union U<T, V, W>(T, V, W)
                    where T : class, new()
                    where V : class, new()
                    /* sibling
                      explanation */
                    where W : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(UnionDeclarationSyntax),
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
                ↓union U<
                    T,
                    V
                >(T, V) where T : class where V : class;↑
                """,
                """
                union U<
                    T,
                    V
                >(T, V)
                    where T : class
                    where V : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_readonly_prefix_and_standalone_terminator_use_structural_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓public readonly
                union U<T>(T, int) where T : class { }
                    ;↑
                """,
                """
                public readonly
                    union U<T>(T, int)
                        where T : class
                { }
                ;
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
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
                ↓union Pet(int, string) { public static int Count; public int Kind => 0; };↑
                """,
                """
                union Pet(int, string)
                {
                    public static int Count;
                    public int Kind => 0;
                };
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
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
                ↓union U(int, string)

                  {


                  }↑
                """,
                """
                union U(int, string)
                {
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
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
                ↓union U(int, string) { // opener

                /* body
                  exact */

                  }↑
                """,
                """
                union U(int, string)
                { // opener
                    /* body
                      exact */
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_between_header_parts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓[A][B]public readonly partial union U<T>(T, int);↑

            ↓union V<T>(T): I where T : class{ };↑

            ↓union W<T, V>(T)where T : new()where V : class;↑

            class AAttribute : System.Attribute;

            class BAttribute : System.Attribute;

            interface I { }
            """,
            """
            [A][B] public readonly partial union U<T>(T, int);

            union V<T>(T) : I where T : class { };

            union W<T, V>(T) where T : new() where V : class;

            class AAttribute : System.Attribute;

            class BAttribute : System.Attribute;

            interface I { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(UnionDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_between_header_parts_and_delimiters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓[A]  [B]  public  readonly  partial  union	 U  <T>  (T, int)  ;↑

            ↓union  V  <T>  (T)  : I  where T : class  {   }  ;↑

            ↓union  W  <T, V>  (T)  where T : new()  where V : class  ;↑

            class AAttribute : System.Attribute;

            class BAttribute : System.Attribute;

            interface I { }
            """,
            """
            [A][B] public readonly partial union U<T>(T, int);

            union V<T>(T) : I where T : class { };

            union W<T, V>(T) where T : new() where V : class;

            class AAttribute : System.Attribute;

            class BAttribute : System.Attribute;

            interface I { }
            """
        );
}

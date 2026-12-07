using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RecordDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_single_clause_start_through_record_host() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓record C<T>
                where T : class
                { }↑
                """,
                """
                record C<T>
                    where T : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_fitting_spellings_sections_and_body_forms() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IMarker { }
            record R;
            record class S(int Value);
            record G<T> : IMarker where T : class, new() { }
            record class H<T>(int Value) where T : class { };
            readonly partial record struct V<T>(T I);
            readonly partial record struct V<T>;
            record struct Empty;
            record struct Braced(int Item) { };
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_positional_parameter_join_removes_header_multiline_trigger() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓record class C<T>
                    (int Value) where T : class;↑
                """,
                """
                record class C<T>(int Value) where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_protected_positional_opener_uses_flat_header_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓record
                    C<T> // positional parameters
                (int Value) where T : class;↑
                """,
                """
                record
                    C<T> // positional parameters
                    (int Value)
                        where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(RecordDeclarationSyntax),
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
                ↓record class
                    C
                <[A] T, U> where T : class where U : class;↑

                class AAttribute : System.Attribute;
                """,
                """
                record class
                    C<[A] T, U>
                        where T : class
                        where U : class;

                class AAttribute : System.Attribute;
                """
            );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_authored_modifier_and_record_keyword_breaks_use_one_continuation_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓public
                partial
                record
                class C<T> where T : class;↑

                ↓public

                readonly partial record
                struct
                Point(int X);↑
                """,
                """
                public
                    partial
                    record
                    class C<T>
                        where T : class;

                public
                    readonly partial record
                    struct
                    Point(int X);
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(RecordDeclarationSyntax),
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
                record B<T, U>(int Value);
                interface IMarker { }

                ↓record C<T>(int Value) : B<T, int>(Value),
                    IMarker where T : class;↑
                """,
                """
                record B<T, U>(int Value);
                interface IMarker { }

                record C<T>(int Value)
                    : B<T, int>(Value),
                        IMarker
                    where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(RecordDeclarationSyntax),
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
                record B(int Value);
                interface IMarker { }

                ↓record class C<T>() :
                    B(1),
                    IMarker where T : class;↑
                """,
                """
                record B(int Value);
                interface IMarker { }

                record class C<T>() :
                    B(1),
                    IMarker
                    where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_three_fitting_clauses_expand_section_and_move_compact_body_intact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓record struct R<T, U, V> where T : class where U : struct where V : class { };↑
                """,
                """
                record struct R<T, U, V>
                    where T : class
                    where U : struct
                    where V : class
                { };
                """
            );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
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
                ↓record class C<T, U> where T : class
                    where U : class;↑
                """,
                """
                record class C<T, U>
                    where T : class
                    where U : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(RecordDeclarationSyntax),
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
                ↓record struct R<T, U, V>
                    where T : class, new() where U : class, new()
                /* sibling
                  explanation */ where V : class
                { }↑
                """,
                """
                record struct R<T, U, V>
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
            typeof(RecordDeclarationSyntax),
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
                ↓record C<T> where T
                        : class;↑
                """,
                """
                record C<T>
                    where T
                        : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_base_and_section_after_canonical_positional_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                record B(int Value);

                ↓[System.Obsolete][System.Serializable] record class C<T>(
                    int First,
                    int Second
                ) : B(First) where T : class;↑
                """,
                """
                record B(int Value);

                [System.Obsolete]
                [System.Serializable]
                record class C<T>(
                    int First,
                    int Second
                )
                    : B(First)
                    where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(RecordDeclarationSyntax),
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
                ↓record C<
                    T,
                    U
                > where T : class where U : class;↑
                """,
                """
                record C<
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
            typeof(MemberDeclarationSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_explicit_member_starts_move_body_without_synthesized_member_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓record class Counter(int Value) { public int Other; public int Last; };↑
                """,
                """
                record class Counter(int Value)
                {
                    public int Other;
                    public int Last;
                };
                """
            );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_empty_body_and_standalone_terminator_keep_authored_forms() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓record C<T>
                    where T : class // final clause


                    // body guard

                    { }

                    ;↑

                ↓readonly record struct D(int Value)
                {

                }
                    ;↑
                """,
                """
                record C<T>
                    where T : class // final clause
                // body guard
                { }
                ;

                readonly record struct D(int Value)
                {
                }
                ;
                """
            );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_comment_only_body_keeps_opener_comment_and_indents_closing_comment_inside() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓record class C { // opener

                // before closer
                    }↑
                """,
                """
                record class C
                { // opener
                    // before closer
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.BlockComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_guarded_positional_semicolon_uses_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓record C(int Value)

                    /* terminator */ ;↑
                """,
                """
                record C(int Value)
                /* terminator */
                ;
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            ExplicitUniqueAttribute = "Empty-interior join precedes host classification"
        )
    ]
    public Task Fix_empty_positional_parameter_join_precedes_attribute_section_and_body_classification() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                using System;

                [Obsolete] record D<T>↓(
                )↑ where T : class { }
                """,
                """
                using System;

                [Obsolete] record D<T>() where T : class { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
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

            ↓[A]	[B]  public  partial  record  A1  { 	 }  ;↑

            ↓record  class  R 	<T>  (T X)  : I<T>  where T : class  { 	 }↑

            ↓readonly  partial  record  struct  S 	<T>  ;↑

            ↓record 	U  ;↑

            ↓record G<T, U> where T : I<T> 	where U : class;↑
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.SerializableAttribute;

            interface I<T> { }

            [A][B] public partial record A1 { };

            record class R<T>(T X) : I<T> where T : class { }

            readonly partial record struct S<T>;

            record U;

            record G<T, U> where T : I<T> where U : class;
            """
        );

    [Test]
    [
        TestArea(
            typeof(RecordDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_around_type_parameters_base_list_and_braces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.SerializableAttribute;

            interface I<T> { }

            ↓[A]record A1;↑

            ↓record class R<T>(T X): I<T>where T : class{}↑

            ↓record struct S<T>where T : class{};↑

            ↓record U{}↑

            ↓record G<T, U> where T : I<T>where U : class;↑
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.SerializableAttribute;

            interface I<T> { }

            [A] record A1;

            record class R<T>(T X) : I<T> where T : class { }

            record struct S<T> where T : class { };

            record U { }

            record G<T, U> where T : I<T> where U : class;
            """
        );
}

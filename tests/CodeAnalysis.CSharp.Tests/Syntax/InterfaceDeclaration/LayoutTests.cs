using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InterfaceDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(InterfaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_forms_and_fitting_variant_constraint_sections() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IEmpty;
            interface IBraced { };
            partial interface I<out T> where T : class { }
            interface P<T, U> where T : class where U : class;
            interface B : IEmpty;
            """
        );

    [Test]
    [
        TestArea(
            typeof(InterfaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_single_clause_start_through_interface_host() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓interface I<T>
                where T : class
                { }↑
                """,
                """
                interface I<T>
                    where T : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(InterfaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_three_short_clauses_expand_section_and_move_compact_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓interface I<T, U, V> where T : class where U : struct where V : class { }↑
                """,
                """
                interface I<T, U, V>
                    where T : class
                    where U : struct
                    where V : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(InterfaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_mixed_inline_and_separated_clauses_expand_together() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓interface I<T, U> where T : class
                    where U : struct { }↑
                """,
                """
                interface I<T, U>
                    where T : class
                    where U : struct
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.MultilineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_siblings_and_guarding_comment_after_constraint_continuation_use_section_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓interface I<T, U, V>

                    where T
                        : class,
                        new() where U : class

                /* sibling
                  explanation */ where V : class
                { }↑
                """,
                """
                interface I<T, U, V>
                    where T
                        : class,
                            new()
                    where U : class
                    /* sibling
                      explanation */
                    where V : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(InterfaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_header_continuations_rebase_base_and_constraints_and_preserve_standalone_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓public

                partial
                interface
                I<T>


                  : System.IDisposable

                where T : class


                  { }
                    ;↑
                """,
                """
                public
                    partial
                    interface
                    I<T>
                        : System.IDisposable
                        where T : class
                { }
                ;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(InterfaceDeclarationSyntax),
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
                ↓interface
                    I
                <in T, out U> where T : class where U : class;↑
                """,
                """
                interface
                    I<in T, out U>
                        where T : class
                        where U : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_base_and_section_after_canonical_variant_type_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓interface I<
                    in T,
                    out U
                > : System.IDisposable where T : class where U : class { }↑
                """,
                """
                interface I<
                    in T,
                    out U
                >
                    : System.IDisposable
                    where T : class
                    where U : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_whole_multiline_base_list_moves_without_changing_entry_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓interface I<T> : System.Collections.Generic.IEnumerable<T>,
                    System.IDisposable where T : class { }↑
                """,
                """
                interface I<T>
                    : System.Collections.Generic.IEnumerable<T>,
                        System.IDisposable
                    where T : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_base_count_expansion_reconciles_whole_list_and_body_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓interface I : System.IDisposable, System.ICloneable, System.IComparable { }↑
                """,
                """
                interface I
                    : System.IDisposable,
                        System.ICloneable,
                        System.IComparable
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_authored_trailing_colon_and_aligned_section() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I<T> :
                System.Collections.Generic.IEnumerable<T>,
                System.IDisposable
                where T : class
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_multiline_constraint_alone_separates_section_and_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓interface I<T> where T
                        : class,
                        new() { }↑
                """,
                """
                interface I<T>
                    where T
                        : class,
                            new()
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MemberDeclarationSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_member_bearing_body_preserves_inline_post_brace_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓interface I { void A(); void B(); };↑
                """,
                """
                interface I
                {
                    void A();
                    void B();
                };
                """
            );

    [Test]
    [
        TestArea(
            typeof(InterfaceDeclarationSyntax),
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
    public Task Fix_empty_multiline_body_removes_gaps_without_collapsing_braces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓interface I

                  {


                  }↑
                """,
                """
                interface I
                {
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(InterfaceDeclarationSyntax),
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
    public Task Fix_comment_only_body_uses_member_baseline_for_comments_and_declaration_baseline_for_closer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓interface I { // opener

                /* body
                  exact */

                  }↑
                """,
                """
                interface I
                { // opener
                    /* body
                      exact */
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(InterfaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_at_header_and_brace_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;

            public interface B;

            ↓[Obsolete]public partial interface I<T>: B{};↑

            ↓interface J<T>where T : class;↑
            """,
            """
            using System;

            public interface B;

            [Obsolete] public partial interface I<T> : B { };

            interface J<T> where T : class;
            """
        );

    [Test]
    [
        TestArea(
            typeof(InterfaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_at_header_and_brace_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;

            public interface B;

            ↓[Obsolete]  	 public  partial  interface  I  <T>  : B  {  }  ;↑

            ↓interface  J  <T>  where T : class  ;↑
            """,
            """
            using System;

            public interface B;

            [Obsolete] public partial interface I<T> : B { };

            interface J<T> where T : class;
            """
        );
}

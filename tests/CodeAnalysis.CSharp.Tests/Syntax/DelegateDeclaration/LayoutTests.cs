using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.DelegateDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_comment_guarded_parameter_opener_uses_flat_header_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓delegate void
                    D<T> // parameters

                  (T value) where T : class;↑
                """,
                """
                delegate void
                    D<T> // parameters
                    (T value)
                        where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_header_comments_follow_components_and_terminator_comments_use_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓delegate /* keyword
                 exact */ void

                  /* name
                   detail */ D<T>()
                where T : class

                      /* terminator
                       detail */ ;↑
                """,
                """
                delegate /* keyword
                 exact */
                    void
                    /* name
                     detail */
                    D<T>()
                        where T : class
                /* terminator
                 detail */
                ;
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task Fix_semicolon_after_trailing_multiline_comment_separates_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[System.Obsolete] delegate void D() /* trailing
                  exact */ ;↑
                """,
                """
                [System.Obsolete]
                delegate void D() /* trailing
                  exact */
                ;
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia =
                TriviaKind.Documentation
                | TriviaKind.MultilineComment
                | TriviaKind.BlockComment
        )
    ]
    public Task No_diagnostic_for_exterior_documentation_and_trailing_comment_breaks() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            /// <summary>
            /// Exact documentation.
            /// </summary>
            [System.Obsolete] delegate void D() /* inline */ ; /* exterior
              exact */
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_single_clause_start_is_discovered_by_delegate() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓delegate void D<T>()
                where T : class;↑
                """,
                """
                delegate void D<T>()
                    where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(QualifiedNameSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_multiline_return_type_separates_type_and_name_before_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓delegate System.Collections.Generic.IEnumerable<
                        T
                    > D<T>() where T : class;↑
                """,
                """
                delegate
                    System.Collections.Generic.IEnumerable<
                        T
                    >
                    D<T>()
                        where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(QualifiedNameSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_multiline_return_type_and_name_at_same_continuation_level() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate
                System.Collections.Generic.Dictionary<
                    int,
                    string
                >
                D<T, U>();
            """
        );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task No_diagnostic_for_inline_headers_and_fitting_constraint_sections() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate void D(int value);
            delegate void E<T>() where T : class, new();

            delegate U F<in T, out U>(T value) /* header */
                where T : class /* sibling */
                where U : class;
            """
        );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_flat_header_continuations_and_standalone_semicolon() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            public
                delegate
                void
                D<T>(T value)
                    where T : class
            ;
            """
        );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_header_continuations_gaps_and_parameter_attachment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓public

                 delegate
                 void

                  D<T>
                  (T value);↑
                """,
                """
                public
                    delegate
                    void
                    D<T>(T value);
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_join_removes_only_multiline_trigger_before_attribute_and_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                using System;

                ↓[Obsolete] delegate T D<T>

                  (T v) where T : class;↑
                """,
                """
                using System;

                [Obsolete] delegate T D<T>(T v) where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_detached_generic_opener_rejoins_name_and_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓delegate U D
                  <in T, out U>
                  (T value) where T : class where U : class;↑
                """,
                """
                delegate U D<in T, out U>(T value)
                    where T : class
                    where U : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_three_fitting_clauses_expand_as_one_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓delegate void D<T, U, V>() where T : class where U : class where V : class;↑
                """,
                """
                delegate void D<T, U, V>()
                    where T : class
                    where U : class
                    where V : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia =
                TriviaKind.MultilineComment
                | TriviaKind.BlockComment,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_mixed_section_starts_and_gaps_preserve_clause_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>() where T : class /* trailing
                 exact */


                        /* sibling */ where U : class, new();↑
                """,
                """
                delegate void D<T, U>()
                    where T : class /* trailing
                 exact */
                    /* sibling */
                    where U : class, new();
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_clause_separates_sibling_from_its_last_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>()
                    where T
                        : class,
                        new() where U : class;↑
                """,
                """
                delegate void D<T, U>()
                    where T
                        : class,
                            new()
                    where U : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_canonical_parameter_child_triggers_section_and_attribute_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[System.Obsolete] delegate void D<T>(
                    T value
                ) where T : class;↑
                """,
                """
                [System.Obsolete]
                delegate void D<T>(
                    T value
                )
                    where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_standalone_semicolon_is_declaration_aligned_and_separates_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[System.Obsolete] public delegate void D()

                      ;↑
                """,
                """
                [System.Obsolete]
                public delegate void D()
                ;
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_header_around_independently_formatted_parameter_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓delegate
                 void
                  D(int first, int second);↑
                """,
                """
                delegate
                    void
                    D(int first, int second);
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Diagnostic,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Diagnostic_for_parent_only_header_violation() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓delegate
             void
              D(int first, int second);↑
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            ExplicitUniqueAttribute = "Empty-interior join precedes host classification"
        )
    ]
    public Task Fix_empty_parameter_join_precedes_attribute_and_section_classification() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                using System;

                [Obsolete] delegate void D<T>↓(
                )↑ where T : class;
                """,
                """
                using System;

                [Obsolete] delegate void D<T>() where T : class;
                """
            );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_missing_whitespace_at_header_and_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            ↓[A]public delegate int[]D<T>()where T : class;↑
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            [A] public delegate int[] D<T>() where T : class;
            """
        );

    [Test]
    [
        TestArea(
            typeof(DelegateDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_at_header_and_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            ↓[A] 	[B(false)]  delegate  int  D  <T>  ()  where T : class  ;↑
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            [A][B(false)] delegate int D<T>() where T : class;
            """
        );
}

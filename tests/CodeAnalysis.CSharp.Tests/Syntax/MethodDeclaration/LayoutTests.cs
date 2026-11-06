using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.MethodDeclaration;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(QualifiedNameSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    public Task No_diagnostic_for_preformatted_multiline_generic_return_type() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public
                    System.Collections.Generic.Dictionary<
                        string,
                        int
                    >
                    M() => null;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(QualifiedNameSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_multiline_generic_return_type_separates_modifiers_and_name_without_changing_type_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓public System.Collections.Generic.Dictionary<
                        string,
                        int
                    > M() => null;↑
            }
            """,
            """
            class C
            {
                public
                    System.Collections.Generic.Dictionary<
                        string,
                        int
                    >
                    M() => null;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_two_fitting_inline_clauses_with_three_type_parameters() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M<T, U, V>() where T : class, new() where U : struct { }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_one_authored_clause_break_moves_all_sibling_starts_without_changing_inline_clause_spacing() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T, U>() where T:class,new()
                        where U : class
                    { }↑
                }
                """,
                """
                class C
                {
                    void M<T, U>()
                        where T:class,new()
                        where U : class
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.BlockComment | TriviaKind.LineComment | TriviaKind.MultilineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_header_boundary_comments_follow_flat_components_without_accumulating_levels() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public /* access */

                static // lifetime
                // result type
                string
                /* method
                   explanation */
                M() =>
                        string.Empty;↑
                }
                """,
                """
                class C
                {
                    public /* access */
                        static // lifetime
                        // result type
                        string
                        /* method
                           explanation */
                        M() =>
                            string.Empty;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.BlockComment | TriviaKind.MultilineComment
    )]
    public Task No_diagnostic_for_compact_methods_with_authored_spacing_and_exterior_comment_breaks() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                [System.Obsolete] static void M (){  } /* exterior
             exact */
                int N()  =>  0 /* inline */  ;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment
    )]
    public Task No_diagnostic_for_flat_continuations_and_comment_guarded_parameter_opener() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public
                    static
                    void
                    M
                    <T, U> // parameters
                    (T first, U second)
                        where T : class
                        where U : class
                { }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_header_boundaries_use_one_flat_continuation_and_name_relative_constraint_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public

                static

                            void

                M

                <T, U>(T first, U second)

                    where T : class
                            where U : class
                        { }↑
                }
                """,
                """
                class C
                {
                    public
                        static
                        void
                        M
                        <T, U>(T first, U second)
                            where T : class
                            where U : class
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_protected_parameter_opener_uses_flat_continuation_without_shifting_list_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T> // parameters

                              (T value)
                    { }↑
                }
                """,
                """
                class C
                {
                    void M<T> // parameters
                        (T value)
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.BlockComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_attribute_sequence_separates_from_multiline_header_and_preserves_list_grouping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete]

                    [System.Diagnostics.DebuggerStepThrough] /* attached */ static
                        void M()
                    { }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]

                    [System.Diagnostics.DebuggerStepThrough] /* attached */
                    static
                        void M()
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.Documentation | TriviaKind.MultilineComment
    )]
    public Task No_diagnostic_when_documentation_and_attribute_contents_alone_are_multiline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                /// <summary>
                /// Exact documentation.
                /// </summary>
                [
                    System.Obsolete(/* attribute
             exact */ "old")
                ]
                void M() { }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty
    )]
    public Task Fix_multiline_header_moves_compact_empty_body_intact_to_first_header_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public
                        static void M() {}↑
                }
                """,
                """
                class C
                {
                    public
                        static void M()
                    {}
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Trivia = TriviaKind.BlockComment,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_body_boundary_removes_structural_gaps_but_preserves_header_comment_and_separate_braces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() /* header */


                    {
                    }↑
                }
                """,
                """
                class C
                {
                    void M() /* header */
                    {
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_bodyless_header_and_standalone_semicolon_use_distinct_continuation_and_declaration_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                interface I
                {
                    ↓int

                                M()


                            ;↑
                }
                """,
                """
                interface I
                {
                    int
                        M()
                    ;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_standalone_semicolon_alone_requires_attribute_header_separation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                interface I
                {
                    ↓[System.Obsolete] void M()
                    ;↑
                }
                """,
                """
                interface I
                {
                    [System.Obsolete]
                    void M()
                    ;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task Fix_expression_semicolon_comment_separates_terminator_and_attributes_without_changing_arrow_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] public int M() =>
                        1 /* explanation
                 unchanged */;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    public int M() =>
                        1 /* explanation
                 unchanged */
                    ;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_constraint_count_expansion_requires_leading_arrow_at_first_header_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓int M<T, U, V>() where T : class where U : class where V : class => 0;↑
                }
                """,
                """
                class C
                {
                    int M<T, U, V>()
                        where T : class
                        where U : class
                        where V : class
                        => 0;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task Fix_header_comment_requires_leading_arrow_without_changing_comment_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓int M() /* header
                 exact */ => 0;↑
                }
                """,
                """
                class C
                {
                    int M() /* header
                 exact */
                        => 0;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        ExplicitUniqueAttribute = "Empty-interior join precedes host classification"
    )]
    public Task Fix_empty_parameter_join_precedes_attribute_section_and_body_classification() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    [System.Obsolete] void M<T>↓(
                    )↑ where T : class { }
                }
                """,
                """
                class C
                {
                    [System.Obsolete] void M<T>() where T : class { }
                }
                """
            );
}

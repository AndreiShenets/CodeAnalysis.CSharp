using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.LocalFunctionStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(QualifiedNameSyntax),
            typeof(LocalFunctionStatementSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_preformatted_multiline_generic_return_type() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    static
                        System.Collections.Generic.Dictionary<
                            string,
                            int
                        >
                        Local()
                            => null;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QualifiedNameSyntax),
            typeof(LocalFunctionStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_multiline_generic_return_type_separates_modifiers_and_name_without_changing_type_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    ↓static System.Collections.Generic.Dictionary<
                            string,
                            int
                        > Local() => null;↑
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    static
                        System.Collections.Generic.Dictionary<
                            string,
                            int
                        >
                        Local()
                            => null;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LocalFunctionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia =
                TriviaKind.BlockComment
                | TriviaKind.MultilineComment
        )
    ]
    public Task No_diagnostic_for_compact_locals_with_inline_and_exterior_comments() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    [System.Obsolete] static void Local() { } /* exterior
                 exact */
                    int Arrow() => 0 /* inline */  ;
                    extern static void F<T>() where T : class;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LocalFunctionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_header_boundaries_use_one_flat_continuation_and_name_relative_constraint_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓static

                    async

                                System.Threading.Tasks.Task

                        Local

                        <T, U>(T first, U second)

                            where T : class
                                    where U : class
                                { }↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        static
                            async
                            System.Threading.Tasks.Task
                            Local<T, U>(T first, U second)
                                where T : class
                                where U : class
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(LocalFunctionStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_parent_only_clause_placement_moves_compact_body_to_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓void Local<T>()
                where T : class { }↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T>()
                            where T : class
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(LocalFunctionStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.BlockComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_attribute_sequence_separates_from_multiline_header_and_removes_list_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓[System.Obsolete]

                        [System.Diagnostics.DebuggerStepThrough] /* attached */ static
                            void Local()
                        { }↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        [System.Obsolete]
                        [System.Diagnostics.DebuggerStepThrough] /* attached */
                        static
                            void Local()
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(LocalFunctionStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Trivia = TriviaKind.BlockComment,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_body_boundary_removes_structural_gaps_but_preserves_header_comment_and_separate_braces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓void Local() /* header */


                        {
                        }↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local() /* header */
                        {
                        }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(LocalFunctionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_extern_header_and_standalone_semicolon_use_distinct_continuation_and_statement_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓static

                                    extern int Local()


                                ;↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        static
                            extern int Local()
                        ;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(LocalFunctionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task
        Fix_expression_semicolon_comment_separates_terminator_and_attributes_without_changing_arrow_interior() =>
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
                .CreateTest()
                .VerifyAsync(
                    """
                    class C
                    {
                        void M()
                        {
                            ↓[System.Obsolete] static int Local() =>
                                1 /* explanation
                         unchanged */;↑
                        }
                    }
                    """,
                    """
                    class C
                    {
                        void M()
                        {
                            [System.Obsolete]
                            static int Local() =>
                                1 /* explanation
                         unchanged */
                            ;
                        }
                    }
                    """
                );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(LocalFunctionStatementSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_constraint_count_expansion_requires_leading_arrow_at_first_header_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓int Local<T, U, V>() where T : class where U : class where V : class => 0;↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        int Local<T, U, V>()
                            where T : class
                            where U : class
                            where V : class
                            => 0;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(LocalFunctionStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            ExplicitUniqueAttribute = "Empty-interior join precedes host classification"
        )
    ]
    public Task Fix_empty_parameter_join_precedes_attribute_section_and_body_classification() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                using System;

                class C
                {
                    void M()
                    {
                        [Obsolete] void Local<T>↓(
                        )↑ where T : class { }
                    }
                }
                """,
                """
                using System;

                class C
                {
                    void M()
                    {
                        [Obsolete] void Local<T>() where T : class { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(LocalFunctionStatementSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine,
            ExplicitUniqueAttribute = "Whitespace-only opener joins"
        )
    ]
    public Task Fix_joins_name_type_parameter_and_parameter_openers() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓void Local
                            <T>

                        (T value) { }↑

                        ↓int Other

                            (int value) => value;↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local<T>(T value) { }

                        int Other(int value) => value;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(LocalFunctionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_local_function_parts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute;

            class C
            {
                void M()
                {
                    ↓[A][B]static@C@F<T>()where T : class=> null;↑
                    ↓static void G(){ }↑
                    static extern void H();
                }
            }
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute;

            class C
            {
                void M()
                {
                    [A][B] static @C @F<T>() where T : class => null;
                    static void G() { }
                    static extern void H();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LocalFunctionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_local_function_parts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute;

            class C
            {
                void M()
                {
                    ↓[A]  [B]  static	@C  @F <T> ()  where T : class  => null  ;↑
                    ↓static  void  G ()  { }↑
                    ↓static  extern  void  H ()  ;↑
                }
            }
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute;

            class C
            {
                void M()
                {
                    [A][B] static @C @F<T>() where T : class => null;
                    static void G() { }
                    static extern void H();
                }
            }
            """
        );
}

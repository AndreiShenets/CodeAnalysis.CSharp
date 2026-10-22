using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.MethodDeclaration.ExpressionBody;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public Task Fix_moves_multiline_expression_below_trailing_arrow_and_normalizes_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    string M() =>	/* keep */ string.Concat(
                  "first"
                )  ; // end
                }↑
                """,
                """
                class C
                {
                    string M() =>	/* keep */
                        string.Concat(
                            "first"
                        )  ; // end
                }
                """
            );

    [Test]
    public Task Fix_parameter_chopping_requires_constraint_expansion_and_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    T Method<T>(T first, T second, T third, T fourth) where T : class => first;
                }↑
                """,
                """
                class C
                {
                    T Method<T>(
                        T first,
                        T second,
                        T third,
                        T fourth
                    )
                        where T : class
                        => first;
                }
                """
            );

    [Test]
    public Task Fix_expression_movement_satisfies_width_without_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓class C
                {
                    int Method(int value) => value + value;
                }↑
                """,
                """
                class C
                {
                    int Method(int value) =>
                        value + value;
                }
                """
            );

    [Test]
    public Task Fix_shifts_standalone_comments_on_both_sides_of_arrow_and_before_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓class C
                {
                	int M()
                 /* before
                   nested */ => /* trailing
                 untouched */
                 /* expression
                	 nested */
                 0
                		/* terminator
                		 nested
                 clamp */
                 ;
                }↑
                """,
                """
                class C
                {
                	int M()
                		/* before
                		  nested */
                		=> /* trailing
                 untouched */
                			/* expression
                				nested */
                			0
                	/* terminator
                	 nested
                clamp */
                	;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_multiline_comment_attached_after_leading_arrow() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M()
                    => /* attached
             keep */
                        0;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_multiline_arrow_comment_after_expanded_constraints_and_wrapped_header() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static int
                    M<T, U>()
                        where T : class
                        where U : class
                    => /* attached
             keep */
                        0;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_consecutive_multiline_arrow_comments_and_attached_line_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M()
                    => /* first
             keep */ /* second
              keep too */ // arrow
                        /* expression */
                        0;
            }
            """
        );

    [Test]
    public Task Fix_separates_comment_before_arrow_and_expression_after_attached_multiline_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M()
                    /* before */ => /* attached
             keep */ 0;
            }↑
            """,
            """
            class C
            {
                int M()
                    /* before */
                    => /* attached
             keep */
                        0;
            }
            """
        );

    [Test]
    public Task Fix_keeps_multiline_arrow_comment_before_attached_line_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M()
                    => /* attached
             keep */	// arrow

             0;
            }↑
            """,
            """
            class C
            {
                int M()
                    => /* attached
             keep */	// arrow
                        0;
            }
            """
        );

    [Test]
    public Task Fix_separates_expression_after_multiline_and_inline_arrow_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M()
                    => /* attached
             keep */  /* arrow */ 0;
            }↑
            """,
            """
            class C
            {
                int M()
                    => /* attached
             keep */  /* arrow */
                        0;
            }
            """
        );

    [Test]
    public Task Fix_keeps_consecutive_multiline_arrow_comments_before_standalone_barrier() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M()
                    => /* first
             keep */ /* second
              keep too */

             /* expression */

              0;
            }↑
            """,
            """
            class C
            {
                int M()
                    => /* first
             keep */ /* second
              keep too */
                        /* expression */
                        0;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_line_comment_before_standalone_multiline_expression_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M()
                    =>// arrow
                        /* expression
             keep */
                        0;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_inline_comment_before_multiline_arrow_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M()
                    => /* first */ /* multiline
             keep */
                        0;
            }
            """
        );

    [Test]
    public Task Fix_separates_comment_before_arrow_and_keeps_attached_line_comment_after_it() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M()

             /* before */ =>  // after

             0;
            }↑
            """,
            """
            class C
            {
                int M()
                    /* before */
                    =>  // after
                        0;
            }
            """
        );

    [Test]
    public Task Fix_trims_gap_and_indents_expression_below_attached_multiline_arrow_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M()
                    => /* attached
             keep */

              0;
            }↑
            """,
            """
            class C
            {
                int M()
                    => /* attached
             keep */
                        0;
            }
            """
        );

    [Test]
    public Task Fix_keeps_arrow_comment_preserving_conditional_expression_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                ↓class C
                {
                    int M()
                        => /* attached
                 keep */

                #if FIRST

                 1 /* first */
                #else

                  2 /* alternate */
                #endif

                 ;
                }↑
                """,
                """
                class C
                {
                    int M()
                        => /* attached
                 keep */
                #if FIRST
                            1 /* first */
                #else

                  2 /* alternate */
                #endif
                    ;
                }
                """
            );

    [Test]
    public Task Fix_keeps_arrow_comment_preserving_conditional_expression_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓class C
                {
                    int M()
                        => /* attached
                 keep */

                #if FIRST

                 1 /* first */
                #else

                  2 /* alternate */
                #endif

                 ;
                }↑
                """,
                """
                class C
                {
                    int M()
                        => /* attached
                 keep */
                #if FIRST

                 1 /* first */
                #else
                            2 /* alternate */
                #endif
                    ;
                }
                """
            );

    [Test]
    public Task Fix_separates_expression_below_comment_within_active_arrow_branch_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                ↓class C
                {
                    int M()

                #if FIRST

                  => /* first
                 keep */ 1
                #else

                 => // second
                   2
                #endif

                 ;
                }↑
                """,
                """
                class C
                {
                    int M()
                #if FIRST
                        => /* first
                 keep */
                            1
                #else

                 => // second
                   2
                #endif
                    ;
                }
                """
            );

    [Test]
    public Task Fix_preserves_comment_in_disabled_arrow_branch_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓class C
                {
                    int M()

                #if FIRST

                  => /* first
                 keep */ 1
                #else

                 => // second
                   2
                #endif

                 ;
                }↑
                """,
                """
                class C
                {
                    int M()
                #if FIRST

                  => /* first
                 keep */ 1
                #else
                        => // second
                            2
                #endif
                    ;
                }
                """
            );

    [Test]
    public Task Fix_preserves_ownership_across_header_constraints_arrow_expression_and_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public/* access */

            static // lifetime

            string
            M<T>

            /* parameters */ () where T : class => /* attached
             keep */ // arrow

             string.Concat(
              "first",
             "last"
            ) /* expression */

             // terminator

               ;


                int N() => 0;
            }↑
            """,
            """
            class C
            {
                public/* access */
                    static // lifetime
                    string
                    M<T>
                    /* parameters */
                    ()
                        where T : class
                    => /* attached
             keep */ // arrow
                        string.Concat(
                            "first",
                            "last"
                        ) /* expression */
                // terminator
                ;


                int N() => 0;
            }
            """
        );

    [Test]
    public Task Fix_uses_two_space_nested_expression_indentation_after_arrow_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class C
                {
                  int M()
                    => // body
                    0;
                }↑
                """,
                """
                class C
                {
                  int M()
                    => // body
                      0;
                }
                """
            );

    [Test]
    public Task Fix_uses_tab_nested_expression_indentation_after_arrow_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("tab")
            .VerifyAsync(
                """
                ↓class C
                {
                	int M()
                		=> // body
                		0;
                }↑
                """,
                """
                class C
                {
                	int M()
                		=> // body
                			0;
                }
                """
            );

    [Test]
    public Task Fix_joins_expression_at_two_space_leading_arrow_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class C
                {
                  int M()
                    =>
                    0;
                }↑
                """,
                """
                class C
                {
                  int M()
                    => 0;
                }
                """
            );

    [Test]
    public Task Fix_joins_expression_to_authored_leading_arrow_after_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M<T>()
                    where T : class
                    =>
                        0;
            }↑
            """,
            """
            class C
            {
                int M<T>()
                    where T : class
                    => 0;
            }
            """
        );

    [Test]
    public Task Fix_moves_trailing_lone_arrow_and_normalizes_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string M<T>()
                    where T : class =>
                    string.Concat(
              "first",
             "second"
            );
            }↑
            """,
            """
            class C
            {
                string M<T>()
                    where T : class
                    => string.Concat(
                        "first",
                        "second"
                    );
            }
            """
        );

    [Test]
    public Task Fix_moves_trailing_lone_arrow_onto_expression_line_with_tabs() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("tab")
            .VerifyAsync(
                """
                ↓class C
                {
                	int M<T>()
                		where T : class =>
                		0;
                }↑
                """,
                """
                class C
                {
                	int M<T>()
                		where T : class
                		=> 0;
                }
                """
            );

    [Test]
    public Task Fix_keeps_separation_when_comment_follows_trailing_arrow_after_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M<T>()
                    where T : class =>/* explanation */
                    0;
            }↑
            """,
            """
            class C
            {
                int M<T>()
                    where T : class
                    =>/* explanation */
                        0;
            }
            """
        );

    [Test]
    public Task Fix_joins_expression_when_header_comment_requires_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M() /* header
             unchanged */ =>
                    0;
            }↑
            """,
            """
            class C
            {
                int M() /* header
             unchanged */
                    => 0;
            }
            """
        );

    [Test]
    public Task Fix_indentation_preserves_inline_arrow_comment_and_semicolon_spacing() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M()
            =>	/* value */  0  ;
            }↑
            """,
            """
            class C
            {
                int M()
                    =>	/* value */  0  ;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_inline_comment_spacing_after_leading_arrow() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M()
                    =>/* first */	/* second */0;
            }
            """
        );

    [Test]
    public Task Fix_retains_nested_declaration_baseline_through_arrow_replacements() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Outer
            {
                namespace Inner
                {
                    class C
                    {
                        class Nested
                        {
                            string
                                M<T, U>()
                                    where T : class
                                    where U : class
                    =>
                    string.Concat(
                "first",
                "second"
            );
                        }
                    }
                }
            }↑
            """,
            """
            namespace Outer
            {
                namespace Inner
                {
                    class C
                    {
                        class Nested
                        {
                            string
                                M<T, U>()
                                    where T : class
                                    where U : class
                                => string.Concat(
                                    "first",
                                    "second"
                                );
                        }
                    }
                }
            }
            """
        );

    [Test]
    public Task Fix_retains_file_scoped_nested_declaration_baseline_with_tabs() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("tab")
            .VerifyAsync(
                """
                ↓namespace N;
                class C
                {
                	class Nested
                	{
                		int M()
                			=>
                					0;
                	}
                }↑
                """,
                """
                namespace N;
                class C
                {
                	class Nested
                	{
                		int M()
                			=> 0;
                	}
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_canonical_expression_body() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest() => string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_expression_body_with_single_type_parameter_constraint_on_same_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest<T>() where T : class => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_expression_body_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest<T>()
                    where T : class => string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>()
                    where T : class
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_expression_body_with_two_type_parameter_constraints_on_same_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest<T, T1>() where T : class where T1 : class => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_expression_body_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest<T, T1>()
                    where T : class
                    where T1 : class => string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest<T, T1>()
                    where T : class
                    where T1 : class
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_expression_body_with_single_line_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest() => string.Empty; // Comment
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_expression_body_with_single_line_comment_with_single_type_parameter_constraint_on_same_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest<T>() where T : class => string.Empty; // Comment
            }
            """
        );

    [Test]
    public Task Fix_expression_body_with_single_line_comment_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest<T>()
                    where T : class => string.Empty; // Comment
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>()
                    where T : class
                    => string.Empty; // Comment
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_expression_body_with_leading_arrow() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest()
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_expression_body_with_leading_arrow_with_single_type_parameter_constraint_on_same_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest<T>() where T : class
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_expression_body_with_leading_arrow_with_single_type_parameter_constraint_on_new_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest<T>()
                    where T : class
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_expression_body_with_leading_arrow_with_two_type_parameter_constraints_on_same_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest<T, T1>() where T : class where T1 : class
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_expression_body_with_leading_arrow_with_two_type_parameter_constraints_on_new_lines() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest<T, T1>()
                    where T : class
                    where T1 : class
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_multiline_expression_body() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest() =>
                    string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_multiline_expression_body_with_single_type_parameter_constraint_on_same_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest<T>() where T : class =>
                    string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_moves_authored_trailing_arrow_below_single_clause_constraint_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest<T>()
                    where T : class =>
                    string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>()
                    where T : class
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_multiline_expression_body_with_two_type_parameter_constraints_on_same_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest<T, T1>() where T : class where T1 : class =>
                    string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_moves_authored_trailing_arrow_below_two_clause_constraint_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest<T, T1>()
                    where T : class
                    where T1 : class =>
                    string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest<T, T1>()
                    where T : class
                    where T1 : class
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_max_line_length_exceeded() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest() => string.Empty;
                }↑
                """,
                """
                class C
                {
                    private static string MethodUnderTest() =>
                        string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest<T>() where T : class => string.Empty;
                }↑
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T>()
                        where T : class
                        => string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest<T, T1>() where T : class where T1 : class => string.Empty;
                }↑
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class
                        => string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_and_arrow_with_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest() => /* trailing */ string.Empty;
                }↑
                """,
                """
                class C
                {
                    private static string
                        MethodUnderTest() => /* trailing */
                        string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_retains_expression_break_at_comment_after_width_expands_single_constraint() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest<T>() where T : class => /* trailing */ string.Empty;
                }↑
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T>()
                        where T : class
                        => /* trailing */
                            string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_and_arrow_with_trailing_comment_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest<T>()
                        where T : class => /* trailing */ string.Empty;
                }↑
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T>()
                        where T : class
                        => /* trailing */ string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_retains_expression_break_at_comment_after_width_expands_two_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest<T, T1>() where T : class where T1 : class => /* trailing */ string.Empty;
                }↑
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class
                        => /* trailing */
                            string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_and_arrow_with_trailing_comment_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class => /* trailing */ string.Empty;
                }↑
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class
                        => /* trailing */ string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_in_arrow_trailing_multiline_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest() => /* multiline
                    comment */ string.Empty;
                }↑
                """,
                """
                class C
                {
                    private static string
                        MethodUnderTest() => /* multiline
                    comment */
                        string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_in_arrow_trailing_multiline_comment_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest<T>() where T : class => /* multiline
                    comment */ string.Empty;
                }↑
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T>()
                        where T : class
                        => /* multiline
                    comment */
                            string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_keeps_arrow_multiline_comment_after_expanded_single_clause_constraint_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest<T>()
                        where T : class => /* multiline
                    comment */ string.Empty;
                }↑
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T>()
                        where T : class
                        => /* multiline
                    comment */
                            string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_in_arrow_trailing_multiline_comment_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest<T, T1>() where T : class where T1 : class => /* multiline
                    comment */ string.Empty;
                }↑
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class
                        => /* multiline
                    comment */
                            string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_keeps_arrow_multiline_comment_after_expanded_two_clause_constraint_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class => /* multiline
                    comment */ string.Empty;
                }↑
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class
                        => /* multiline
                    comment */
                            string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_and_expression_body_has_trailing_multiline_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest() => string.Empty /* multiline
                comment */;
                }↑
                """,
                """
                class C
                {
                    private static string MethodUnderTest() =>
                        string.Empty /* multiline
                comment */
                    ;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_and_expression_body_has_trailing_multiline_comment_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest<T>() where T : class => string.Empty /* multiline
                comment */;
                }↑
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T>()
                        where T : class
                        => string.Empty /* multiline
                comment */
                    ;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_and_expression_body_has_trailing_multiline_comment_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest<T>()
                        where T : class => string.Empty /* multiline
                comment */;
                }↑
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T>()
                        where T : class
                        => string.Empty /* multiline
                comment */
                    ;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_and_expression_body_has_trailing_multiline_comment_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest<T, T1>() where T : class where T1 : class => string.Empty /* multiline
                comment */;
                }↑
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class
                        => string.Empty /* multiline
                comment */
                    ;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_and_expression_body_has_trailing_multiline_comment_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class => string.Empty /* multiline
                comment */;
                }↑
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class
                        => string.Empty /* multiline
                comment */
                    ;
                }
                """
            );

    [Test]
    public Task Fix_when_expression_body_multiline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest()	 =>	GetValue(
                        1,
                        2,
                        3
                    );

                    static string GetValue(params int[] values) => string.Join(',', values);
                }↑
                """,
                """
                class C
                {
                    private static string MethodUnderTest()	 =>
                        GetValue(
                            1,
                            2,
                            3
                        );

                    static string GetValue(params int[] values) => string.Join(',', values);
                }
                """
            );

    [Test]
    public Task Fix_when_expression_body_multiline_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest<T>() where T : class => GetValue(
                        1,
                        2,
                        3
                    );

                    static string GetValue(params int[] values) => string.Join(',', values);
                }↑
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T>() where T : class =>
                        GetValue(
                            1,
                            2,
                            3
                        );

                    static string GetValue(params int[] values) => string.Join(',', values);
                }
                """
            );

    [Test]
    public Task Fix_when_expression_body_multiline_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    private static string MethodUnderTest<T>()
                        where T : class => GetValue(
                        1,
                        2,
                        3
                    );

                    static string GetValue(params int[] values) => string.Join(',', values);
                }↑
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T>()
                        where T : class
                        => GetValue(
                            1,
                            2,
                            3
                        );

                    static string GetValue(params int[] values) => string.Join(',', values);
                }
                """
            );

    [Test]
    public Task Fix_when_expression_is_already_on_new_line_but_wrongly_indented() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest() =>
            string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest() =>
                    string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_expression_is_already_on_new_line_but_wrongly_indented_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest<T>() where T : class =>
            string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>() where T : class =>
                    string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_expression_is_already_on_new_line_but_wrongly_indented_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest<T>()
                    where T : class =>
            string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>()
                    where T : class
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_is_wrongly_indented() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest()
            => string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest()
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_is_wrongly_indented_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest<T>() where T : class
            => string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>() where T : class
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_is_wrongly_indented_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest<T>()
                    where T : class
            => string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>()
                    where T : class
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_header_has_trailing_multiline_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest() /* multi
            line */=> string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest() /* multi
            line */
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_header_has_trailing_multiline_comment_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest<T>() where T : class /* multi
            line */=> string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>() where T : class /* multi
            line */
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_header_has_trailing_multiline_comment_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest<T>()
                    where T : class /* multi
            line */=> string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>()
                    where T : class /* multi
            line */
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_removes_trailing_header_whitespace_without_spacing_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest() 
                    =>string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest()
                    =>string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_removes_trailing_inline_constraint_whitespace_without_spacing_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest<T>() where T : class 
                    =>string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>() where T : class
                    =>string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_unspaced_leading_arrow_after_newlined_constraint() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest<T>()
                    where T : class
                    =>string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_removes_trailing_header_whitespace_preserving_inline_arrow_spacing() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest() 
                    =>    string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest()
                    =>    string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_removes_trailing_inline_constraint_whitespace_preserving_arrow_spacing() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest<T>() where T : class 
                    =>    string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>() where T : class
                    =>    string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_excess_leading_arrow_spacing_after_newlined_constraint() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest<T>()
                    where T : class
                    =>    string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_separates_expression_below_multiline_comment_attached_to_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest()
                    // Arrow leading comment
                    => /* multi
                line */ string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest()
                    // Arrow leading comment
                    => /* multi
                line */
                        string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_separates_expression_below_multiline_arrow_comment_with_inline_constraint() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest<T>() where T : class
                    // Arrow leading comment
                    => /* multi
                line */ string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>() where T : class
                    // Arrow leading comment
                    => /* multi
                line */
                        string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_separates_expression_below_multiline_arrow_comment_with_expanded_constraint() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest<T>()
                    where T : class
                    // Arrow leading comment
                    => /* multi
                line */ string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>()
                    where T : class
                    // Arrow leading comment
                    => /* multi
                line */
                        string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_and_expression_with_leading_multiline_comment_with_new_lines_trimming() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest()
                    // Arrow leading comment
                    => 
            
                    /* multi
                        line */ 
            
                    string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest()
                    // Arrow leading comment
                    =>
                        /* multi
                            line */
                        string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_and_expression_with_leading_multiline_comment_with_new_lines_trimming_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest<T>() where T : class
                    // Arrow leading comment
                    => 
            
                    /* multi
                        line */ 
            
                    string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>() where T : class
                    // Arrow leading comment
                    =>
                        /* multi
                            line */
                        string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_and_expression_with_leading_multiline_comment_with_new_lines_trimming_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static string MethodUnderTest<T>()
                    where T : class
                    // Arrow leading comment
                    => 
            
                    /* multi
                        line */ 
            
                    string.Empty;
            }↑
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>()
                    where T : class
                    // Arrow leading comment
                    =>
                        /* multi
                            line */
                        string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_split_modifiers_require_expression_below_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public
                    static string M() => string.Empty;
            }↑
            """,
            """
            class C
            {
                public
                    static string M() =>
                    string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_split_name_and_constraints_require_expression_below_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string
                    M<T, U>()
                        where T : class
                        where U : class => string.Empty;
            }↑
            """,
            """
            class C
            {
                string
                    M<T, U>()
                        where T : class
                        where U : class
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_detached_lists_require_expression_below_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string M
                    <T>
                    () => string.Empty;
            }↑
            """,
            """
            class C
            {
                string M
                    <T>
                    () =>
                    string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_composed_multiline_list_boundaries_and_expression_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    string M(
                int value
                            ) => string.Empty;
                }↑
                """,
                """
                class C
                {
                    string M(
                        int value
                    ) =>
                        string.Empty;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_leading_arrow_after_fully_split_header() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public
                    static
                    string
                    M
                    <T>
                    ()
                        where T : class
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_is_indented_relative_to_constraint_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string
                    M<T>()
                        where T : class
                            => string.Empty;
            }↑
            """,
            """
            class C
            {
                string
                    M<T>()
                        where T : class
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_when_inline_arrow_has_no_preceding_space() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M()=> 0;
            }
            """
        );

    [Test]
    public Task No_diagnostic_when_inline_arrow_has_excess_preceding_space() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M() 	  => 0;
            }
            """
        );

    [Test]
    public Task No_diagnostic_when_trailing_arrow_has_no_space_before_expression() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M() =>0;
            }
            """
        );

    [Test]
    public Task No_diagnostic_when_trailing_arrow_has_excess_space_before_expression() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M() => 	  0;
            }
            """
        );

    [Test]
    public Task Fix_joins_expression_below_isolated_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M()
                    =>
                        0;
            }↑
            """,
            """
            class C
            {
                int M()
                    => 0;
            }
            """
        );

    [Test]
    public Task Fix_when_one_blank_line_separates_leading_arrow_and_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M()
                    =>

                    0;
            }↑
            """,
            """
            class C
            {
                int M()
                    => 0;
            }
            """
        );

    [Test]
    public Task Fix_when_multiple_blank_lines_surround_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M()


                    =>


                    0;
            }↑
            """,
            """
            class C
            {
                int M()
                    => 0;
            }
            """
        );

    [Test]
    public Task Fix_when_whitespace_only_lines_surround_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M()
             	
                    =>
             	
                    0;
            }↑
            """,
            """
            class C
            {
                int M()
                    => 0;
            }
            """
        );

    [Test]
    public Task Fix_when_one_blank_line_follows_trailing_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M() =>

                    0;
            }↑
            """,
            """
            class C
            {
                int M() =>
                    0;
            }
            """
        );

    [Test]
    public Task Fix_when_multiple_blank_lines_follow_trailing_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M() =>


                    0;
            }↑
            """,
            """
            class C
            {
                int M() =>
                    0;
            }
            """
        );

    [Test]
    public Task Fix_when_whitespace_only_line_follows_trailing_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M() =>
             	
                    0;
            }↑
            """,
            """
            class C
            {
                int M() =>
                    0;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_line_comment_after_header() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                string M() // explanation
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_single_line_block_comment_after_header() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                string M() /* explanation */ => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_preserves_line_comment_after_trailing_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string M() => // explanation

            string.Empty;
            }↑
            """,
            """
            class C
            {
                string M() => // explanation
                    string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_single_line_block_comment_after_trailing_arrow() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                string M() => /* explanation */ string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_multiline_comment_after_trailing_arrow_requires_expression_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string M() => /* explanation
             unchanged */ string.Empty;
            }↑
            """,
            """
            class C
            {
                string M() => /* explanation
             unchanged */
                    string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_preserves_line_comment_after_leading_arrow_and_indents_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string M()
                    => // explanation

                        string.Empty;
            }↑
            """,
            """
            class C
            {
                string M()
                    => // explanation
                        string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_line_comment_after_leading_arrow() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                string M()
                    => // explanation
                        string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_single_line_block_comment_after_leading_arrow() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                string M()
                    => /* explanation */ string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_same_line_comment_precedes_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string M()
                    /* explanation */ => string.Empty;
            }↑
            """,
            """
            class C
            {
                string M()
                    /* explanation */
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_standalone_comment_before_leading_arrow() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                string M()
                    /* explanation */
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_multiline_comment_precedes_leading_arrow_on_its_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string M()
                    /* explanation
             unchanged */ => string.Empty;
            }↑
            """,
            """
            class C
            {
                string M()
                    /* explanation
             unchanged */
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_preserves_standalone_line_comment_between_arrow_and_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string M() =>

            // explanation

            string.Empty;
            }↑
            """,
            """
            class C
            {
                string M() =>
                    // explanation
                    string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_preserves_standalone_block_comment_after_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string M()
                    =>

            /* explanation */

            string.Empty;
            }↑
            """,
            """
            class C
            {
                string M()
                    =>
                        /* explanation */
                        string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_preserves_adjacent_comment_order_at_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string M()
                    /* first */ /* second */ => string.Empty;
            }↑
            """,
            """
            class C
            {
                string M()
                    /* first */ /* second */
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_preserves_mixed_trailing_and_standalone_comment_order() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string M() => /* first */ // second

            /* third

             unchanged */

            // fourth
            string.Empty;
            }↑
            """,
            """
            class C
            {
                string M() => /* first */ // second
                    /* third

                     unchanged */
                    // fourth
                    string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_moves_multiline_lambda_start_and_composes_block_internals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                System.Func<int> M() => () => {
             return 1;
            };
            }↑
            """,
            """
            class C
            {
                System.Func<int> M() =>
                    () => {
                        return 1;
                    };
            }
            """
        );

    [Test]
    public Task Fix_moves_multiline_conditional_start_without_shifting_descendants() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M(bool value) => value
             ? 1
                       : 2;
            }↑
            """,
            """
            class C
            {
                int M(bool value) =>
                    value
             ? 1
                       : 2;
            }
            """
        );

    [Test]
    public Task Fix_moves_multiline_literal_without_changing_its_contents() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string M() => @"first

             last";
            }↑
            """,
            """
            class C
            {
                string M() =>
                    @"first

             last";
            }
            """
        );

    [Test]
    public Task Fix_moves_raw_literal_without_changing_content_or_closing_delimiter() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """"
            ↓class C
            {
                string M() => """
                  first

                  last
                  """;
            }↑
            """",
            """"
            class C
            {
                string M() =>
                    """
                  first

                  last
                  """;
            }
            """"
        );

    [Test]
    public Task Fix_arguments_at_accepted_expression_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    string M() =>
                        string.Concat(
                 "first",

                           "last"
                );
                }↑
                """,
                """
                class C
                {
                    string M() =>
                        string.Concat(
                            "first",
                            "last"
                        );
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_exterior_multiline_comment_after_expression_body() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                string M() => string.Empty;
                /* exterior
                   comment */
                string N() => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_documented_attribute_preserves_inline_expression_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    /// <summary>
                    /// Returns an empty string.
                    /// </summary>
                    [System.Obsolete(/* explanation
                       unchanged */ "Old API")]
                    string M() => string.Empty;
                }↑
                """,
                """
                class C
                {
                    /// <summary>
                    /// Returns an empty string.
                    /// </summary>
                    [
                        System.Obsolete(/* explanation
                       unchanged */ "Old API")
                    ]
                    string M() => string.Empty;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_multiline_comment_after_semicolon() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                string M() => string.Empty; /* explanation
             unchanged */
            }
            """
        );

    [Test]
    public Task Fix_preserves_excluded_trivia_and_adjacent_members_when_moving_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                /// <summary>Returns a multiline string.</summary>
                [System.Obsolete]

                public string M() =>@"first

             last";


                /* exterior
                   comment */
                [System.Obsolete(/* attribute
                   comment */ "Old API")]
                string N() => string.Empty;
            }↑
            """,
            """
            class C
            {
                /// <summary>Returns a multiline string.</summary>
                [System.Obsolete]

                public string M() =>
                    @"first

             last";


                /* exterior
                   comment */
                [
                    System.Obsolete(/* attribute
                   comment */ "Old API")
                ]
                string N() => string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_single_line_block_comment_after_semicolon() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                string M() => string.Empty; /* explanation */
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_expression_with_attached_multiline_comment_and_adjacent_members() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                string M() => string.Empty; /* first */ /* attached
             unchanged */

                string N() => string.Empty; // trailing
                /* exterior
                   comment */
                string O() => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_overlong_expression_with_attached_multiline_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                ↓class C
                {
                    string M() =>string.Empty; /* c
                       comment */
                }↑
                """,
                """
                class C
                {
                    string M() =>
                        string.Empty; /* c
                       comment */
                }
                """
            );

    [Test]
    public Task No_diagnostic_when_semicolon_has_separating_whitespace() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M() => 0 	  ;
            }
            """
        );

    [Test]
    public Task No_diagnostic_when_semicolon_is_on_next_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M() =>
                    0
                ;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_standalone_semicolon_aligned_with_public_modifier() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public int M()
                    => 0
                ;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_standalone_semicolon_below_separated_leading_arrow_expression_with_modifier() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public int M()
                    => // expression
                        0
                ;
            }
            """
        );

    [Test]
    public Task Fix_aligns_standalone_semicolon_with_int_return_type() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M() =>
                    0
                    ;
            }↑
            """,
            """
            class C
            {
                int M() =>
                    0
                ;
            }
            """
        );

    [Test]
    public Task Fix_aligns_standalone_semicolon_with_public_modifier() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                public int M()
                    => // expression
                        0
                    ;
            }↑
            """,
            """
            class C
            {
                public int M()
                    => // expression
                        0
                ;
            }
            """
        );

    [Test]
    public Task Fix_when_one_blank_line_precedes_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M() =>
                    0

                ;
            }↑
            """,
            """
            class C
            {
                int M() =>
                    0
                ;
            }
            """
        );

    [Test]
    public Task Fix_when_multiple_blank_lines_precede_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M() =>
                    0


                ;
            }↑
            """,
            """
            class C
            {
                int M() =>
                    0
                ;
            }
            """
        );

    [Test]
    public Task Fix_when_whitespace_only_lines_precede_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M() =>
                    0
             	
            	
                ;
            }↑
            """,
            """
            class C
            {
                int M() =>
                    0
                ;
            }
            """
        );

    [Test]
    public Task Fix_removes_semicolon_gap_and_normalizes_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string M() =>
                    string.Concat(
              "first", "last"
            )

                ;
            }↑
            """,
            """
            class C
            {
                string M() =>
                    string.Concat(
                        "first",
                        "last"
                    )
                ;
            }
            """
        );

    [Test]
    public Task Fix_removes_standalone_semicolon_gap_and_preserves_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M()
                    => 0

                ; // explanation
            }↑
            """,
            """
            class C
            {
                int M()
                    => 0
                ; // explanation
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_same_line_comment_before_semicolon() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                string M() => string.Empty /* explanation */;
            }
            """
        );

    [Test]
    public Task Fix_preserves_same_line_comment_when_removing_standalone_semicolon_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string M() =>
                    string.Empty /* explanation */

                ;
            }↑
            """,
            """
            class C
            {
                string M() =>
                    string.Empty /* explanation */
                ;
            }
            """
        );

    [Test]
    public Task Fix_when_multiline_comment_before_semicolon_requires_expression_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    string M() => string.Empty /* explanation
                 unchanged */;
                }↑
                """,
                """
                class C
                {
                    string M() =>
                        string.Empty /* explanation
                 unchanged */
                    ;
                }
                """
            );

    [Test]
    public Task Fix_separates_semicolon_below_multiline_comment_after_leading_arrow_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    public int M()
                        => 1 /* explanation
                 unchanged */ ;
                }↑
                """,
                """
                class C
                {
                    public int M()
                        => 1 /* explanation
                 unchanged */
                    ;
                }
                """
            );

    [Test]
    public Task Fix_separates_semicolon_without_joining_authored_trailing_arrow_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    int M() =>
                        1 /* explanation
                 unchanged */;
                }↑
                """,
                """
                class C
                {
                    int M() =>
                        1 /* explanation
                 unchanged */
                    ;
                }
                """
            );

    [Test]
    public Task Fix_aligns_comment_separated_semicolon_after_nested_wrapped_header_and_guarded_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class Outer
                {
                  class C
                  {
                    public static int
                      M<T>()
                        where T : class
                      => // expression
                        1 /* explanation
                 unchanged */;
                  }
                }↑
                """,
                """
                class Outer
                {
                  class C
                  {
                    public static int
                      M<T>()
                        where T : class
                      => // expression
                        1 /* explanation
                 unchanged */
                    ;
                  }
                }
                """
            );

    [Test]
    public Task Fix_moves_expression_but_preserves_already_separated_comment_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    int M() => 1 /* explanation
                 unchanged */
                    ;
                }↑
                """,
                """
                class C
                {
                    int M() =>
                        1 /* explanation
                 unchanged */
                    ;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_separated_semicolon_after_trailing_arrow_expression_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M() =>
                    1 /* explanation
             unchanged */
                ;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_separated_semicolon_after_guarded_leading_arrow_expression_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public int M()
                    => // expression
                        1 /* explanation
             unchanged */
                ;
            }
            """
        );

    [Test]
    public Task Fix_preserves_line_comment_barrier_before_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string M() =>
                    string.Empty // explanation

            ;
            }↑
            """,
            """
            class C
            {
                string M() =>
                    string.Empty // explanation
                ;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_line_comment_barrier_before_semicolon() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                string M() =>
                    string.Empty // explanation
                ;
            }
            """
        );

    [Test]
    public Task Fix_preserves_standalone_comment_barrier_before_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string M()
                    => string.Empty

            /* explanation */

                        ;
            }↑
            """,
            """
            class C
            {
                string M()
                    => string.Empty
                /* explanation */
                ;
            }
            """
        );

    [Test]
    public Task Fix_preserves_standalone_multiline_comment_before_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string M() =>
                    string.Empty

            /* explanation

             unchanged */

            ;
            }↑
            """,
            """
            class C
            {
                string M() =>
                    string.Empty
                /* explanation

                 unchanged */
                ;
            }
            """
        );

    [Test]
    public Task Fix_anchors_standalone_semicolon_to_first_header_token() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string
                    M<T>()
                        where T : class
                    => string.Empty // explanation
                            ;
            }↑
            """,
            """
            class C
            {
                string
                    M<T>()
                        where T : class
                    => string.Empty // explanation
                ;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_standalone_semicolon_below_separated_leading_arrow_expression() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M()
                    => // expression
                        0
                ;
            }
            """
        );

    [Test]
    public Task Fix_uses_nested_two_space_header_baseline_for_semicolon_after_multiline_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class C
                {
                  class Nested
                  {
                    string
                      M<T>()
                        where T : class
                      => // expression
                        string.Concat(
                 "first",

                   "last"
                )

                        ;
                  }
                }↑
                """,
                """
                class C
                {
                  class Nested
                  {
                    string
                      M<T>()
                        where T : class
                      => // expression
                        string.Concat(
                          "first",
                          "last"
                        )
                    ;
                  }
                }
                """
            );

    [Test]
    public Task Fix_preserves_mixed_semicolon_comments_partitioned_by_directive() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string M()
                    => // expression
                        string.Empty  /* attached */ // value

            /* terminator

             unchanged */

            #pragma warning disable CS0618

            // final

                        ;  /* trailing
             unchanged */


                int N() => 0;
            }↑
            """,
            """
            class C
            {
                string M()
                    => // expression
                        string.Empty  /* attached */ // value
                /* terminator

                 unchanged */
            #pragma warning disable CS0618
                // final
                ;  /* trailing
             unchanged */


                int N() => 0;
            }
            """
        );

    [Test]
    public Task Fix_preserves_directives_between_header_and_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M()

            #pragma warning disable CS0618

            => 0;
            }↑
            """,
            """
            class C
            {
                int M()
            #pragma warning disable CS0618
                    => 0;
            }
            """
        );

    [Test]
    public Task Fix_preserves_directive_barrier_between_leading_arrow_and_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M()
                    =>

            #nullable enable

            0;
            }↑
            """,
            """
            class C
            {
                int M()
                    =>
            #nullable enable
                        0;
            }
            """
        );

    [Test]
    public Task Fix_preserves_comments_partitioned_by_directive_before_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M()
                    => // first

            #pragma warning disable CS0618

            /* second
             unchanged */

            0;
            }↑
            """,
            """
            class C
            {
                int M()
                    => // first
            #pragma warning disable CS0618
                        /* second
                         unchanged */
                        0;
            }
            """
        );

    [Test]
    public Task Fix_preserves_active_and_disabled_expression_branches_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                ↓class C
                {
                    int M() =>
                #if FIRST

                1
                #else
                  2    /* disabled */
                #endif

                ;
                }↑
                """,
                """
                class C
                {
                    int M() =>
                #if FIRST
                        1
                #else
                  2    /* disabled */
                #endif
                    ;
                }
                """
            );

    [Test]
    public Task Fix_preserves_active_and_disabled_expression_branches_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓class C
                {
                    int M() =>
                #if FIRST

                1
                #else
                  2    /* disabled */
                #endif

                ;
                }↑
                """,
                """
                class C
                {
                    int M() =>
                #if FIRST

                1
                #else
                        2    /* disabled */
                #endif
                    ;
                }
                """
            );

    [Test]
    public Task Fix_preserves_directive_barrier_before_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M() =>
                    0

            #pragma warning disable CS0618

            ;
            }↑
            """,
            """
            class C
            {
                int M() =>
                    0
            #pragma warning disable CS0618
                ;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_directive_barrier_before_semicolon() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M()
                    => 0
            #pragma warning disable CS0618
                ;
            }
            """
        );

    [Test]
    public Task Fix_moves_overlong_expression_without_joining_standalone_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓class C
                {
                    int M() => 12345
                    ;
                }↑
                """,
                """
                class C
                {
                    int M() =>
                        12345
                    ;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_expression_body_one_character_below_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(18)
            .VerifyAsync(
                """
                class C
                {
                    int M() => 0;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_expression_body_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(17)
            .VerifyAsync(
                """
                class C
                {
                    int M() => 0;
                }
                """
            );

    [Test]
    public Task Fix_when_expression_body_is_one_character_above_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                ↓class C
                {
                    int M() => 0;
                }↑
                """,
                """
                class C
                {
                    int M() =>
                        0;
                }
                """
            );

    [Test]
    public Task Fix_includes_trailing_semicolon_comment_in_line_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓class C
                {
                    int M() => 0; // explanation
                }↑
                """,
                """
                class C
                {
                    int M() =>
                        0; // explanation
                }
                """
            );

    [Test]
    public Task Fix_preserves_leading_arrow_during_header_width_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓class C
                {
                    public static int Method()
                        => 0;
                }↑
                """,
                """
                class C
                {
                    public static
                        int
                        Method()
                        => 0;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_unavoidable_expression_width_after_available_fallbacks() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    string M() =>
                        "An indivisible string longer than the configured limit";
                }
                """
            );

    [Test]
    public Task Fix_expands_whole_constraint_section_before_name_and_preserves_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓class C
                {
                    int M<T, U>() where T : class where U : class
                        => 0;
                }↑
                """,
                """
                class C
                {
                    int M<T, U>()
                        where T : class
                        where U : class
                        => 0;
                }
                """
            );

    [Test]
    public Task Fix_uses_two_space_expression_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class C
                {
                  int M() =>
                        0;
                }↑
                """,
                """
                class C
                {
                  int M() =>
                    0;
                }
                """
            );

    [Test]
    public Task Fix_when_two_constraint_clauses_share_authored_continuation_line_with_trailing_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M<T, U>()
                    where T : class where U : class => 0;
            }↑
            """,
            """
            class C
            {
                int M<T, U>()
                    where T : class
                    where U : class
                    => 0;
            }
            """
        );

    [Test]
    public Task Fix_when_three_inline_constraint_clauses_require_expression_body_below_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M<T, U, V>() where T : class where U : class where V : class => 0;
            }↑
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
    public Task No_diagnostic_for_expanded_three_clause_constraint_section_with_leading_arrow() =>
        StructuralHonestyAnalyzer.VerifyAsync(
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
    public Task Fix_expands_conditional_constraints_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                ↓class C
                {
                    int M<T, U, V>() where T : class

                #if FIRST

                where U : class
                #else
                  where U:struct /* alternate */
                #endif

                where V : class => 0;
                }↑
                """,
                """
                class C
                {
                    int M<T, U, V>()
                        where T : class
                #if FIRST
                        where U : class
                #else
                  where U:struct /* alternate */
                #endif
                        where V : class
                        => 0;
                }
                """
            );

    [Test]
    public Task Fix_expands_conditional_constraints_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓class C
                {
                    int M<T, U, V>() where T : class

                #if FIRST

                where U : class
                #else
                  where U:struct /* alternate */
                #endif

                where V : class => 0;
                }↑
                """,
                """
                class C
                {
                    int M<T, U, V>()
                        where T : class
                #if FIRST

                where U : class
                #else
                        where U:struct /* alternate */
                #endif
                        where V : class
                        => 0;
                }
                """
            );

    [Test]
    public Task Fix_keeps_multiline_arrow_comment_after_preceding_inline_comment_during_constraint_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M<T, U>() where T : class
                    where U : class => /* first */ /* multiline
             unchanged */ /* last */ 0;
            }↑
            """,
            """
            class C
            {
                int M<T, U>()
                    where T : class
                    where U : class
                    => /* first */ /* multiline
             unchanged */ /* last */
                        0;
            }
            """
        );

    [Test]
    public Task Fix_keeps_mixed_arrow_comments_in_order_after_constraint_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M<T, U>() where T : class
                    where U : class => /* multiline
             unchanged */ // arrow

                    0;
            }↑
            """,
            """
            class C
            {
                int M<T, U>()
                    where T : class
                    where U : class
                    => /* multiline
             unchanged */ // arrow
                        0;
            }
            """
        );

    [Test]
    public Task Fix_keeps_required_arrow_comment_without_crossing_directive() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M<T, U>() where T : class
                    where U : class => /* first
             unchanged */

            #pragma warning disable CS0618

                /* second */ 0;
            }↑
            """,
            """
            class C
            {
                int M<T, U>()
                    where T : class
                    where U : class
                    => /* first
             unchanged */
            #pragma warning disable CS0618
                        /* second */
                        0;
            }
            """
        );

    [Test]
    public Task Fix_joins_required_arrow_while_preserving_standalone_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private static int
                    M<T, U>() where T : class where U : class =>

                        0
                ;
            }↑
            """,
            """
            class C
            {
                private static int
                    M<T, U>()
                        where T : class
                        where U : class
                    => 0
                ;
            }
            """
        );

    [Test]
    public Task Fix_expands_three_constraints_with_configured_lf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C\r\n{\r\n    int M<T, U, V>() where T : class where U : class where V : class => 0;\r\n}↑",
                "class C\r\n{\r\n    int M<T, U, V>()\n        where T : class\n        where U : class\n        where V : class\n        => 0;\r\n}"
            );

    [Test]
    public Task Fix_expands_three_constraints_with_configured_cr() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithEndOfLine("cr")
            .VerifyAsync(
                """
                ↓class C
                {
                    int M<T, U, V>() where T : class where U : class where V : class => 0;
                }↑
                """,
                "class C\n{\n    int M<T, U, V>()\r        where T : class\r        where U : class\r        where V : class\r        => 0;\n}"
            );

    [Test]
    public Task Fix_expands_three_constraints_with_configured_crlf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓class C\r{\r    int M<T, U, V>() where T : class where U : class where V : class => 0;\r}↑",
                "class C\r{\r    int M<T, U, V>()\r\n        where T : class\r\n        where U : class\r\n        where V : class\r\n        => 0;\r}"
            );

    [Test]
    public Task Fix_preserves_existing_header_ending_while_inferring_required_arrow_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            "↓class C\r\n{\n    public\rint M<T>() where T : class =>\t0;\n}↑",
            "class C\r\n{\n    public\r        int M<T>()\r\n            where T : class\r\n        =>\t0;\n}"
        );

    [Test]
    public Task Fix_applies_configured_whitespace_across_header_arrow_and_semicolon_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("TaB")
            .WithIndentSize(3)
            .WithEndOfLine("LF")
            .VerifyAsync(
                "↓class C\r\n{\r\n\tpublic\r  string\tM<T>() where T : class => /* attached\r unchanged */ @\"first\r\n last\"\r\n ;\r\n}↑",
                "class C\r\n{\r\n\tpublic\n\t\tstring\tM<T>()\n\t\t\twhere T : class\n\t\t=> /* attached\r unchanged */\n\t\t\t@\"first\r\n last\"\n\t;\r\n}"
            );

    [Test]
    public Task Fix_expands_constraint_section_after_multiline_return_type_without_changing_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                System.Collections.Generic.IEnumerable<

                    T> M<T, U>() where T : class where U : class => null;
            }↑
            """,
            """
            class C
            {
                System.Collections.Generic.IEnumerable<

                    T> M<T, U>()
                        where T : class
                        where U : class
                    => null;
            }
            """
        );

    [Test]
    public Task Fix_preserves_arrow_line_comment_after_expanded_constraint_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                string M<T>()
                    where T : class => // explanation

                    string.Empty;
            }↑
            """,
            """
            class C
            {
                string M<T>()
                    where T : class
                    => // explanation
                        string.Empty;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_arrow_line_comment_after_expanded_constraint_section() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                string M<T>()
                    where T : class
                    => // explanation
                        string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_keeps_constraint_and_arrow_comments_with_their_parts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M<T>()
                    where T : class /* constraint */ => /* body */ 0;
            }↑
            """,
            """
            class C
            {
                int M<T>()
                    where T : class /* constraint */
                    => /* body */ 0;
            }
            """
        );

    [Test]
    public Task Fix_preserves_standalone_expression_comment_when_constraint_section_requires_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M<T>()
                    where T : class =>

                    // expression

                    0;
            }↑
            """,
            """
            class C
            {
                int M<T>()
                    where T : class
                    =>
                        // expression
                        0;
            }
            """
        );

    [Test]
    public Task Fix_preserves_expression_directive_when_constraint_section_requires_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M<T>()
                    where T : class =>

            #pragma warning disable CS0618

                    0;
            }↑
            """,
            """
            class C
            {
                int M<T>()
                    where T : class
                    =>
            #pragma warning disable CS0618
                        0;
            }
            """
        );

    [Test]
    public Task Fix_preserves_constraint_comment_and_directive_before_required_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M<T>()
                    where T : class // constraint

            #pragma warning disable CS0618

            => 0;
            }↑
            """,
            """
            class C
            {
                int M<T>()
                    where T : class // constraint
            #pragma warning disable CS0618
                    => 0;
            }
            """
        );

    [Test]
    public Task Fix_requires_leading_arrow_after_expanding_mixed_constraint_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M<T, U>() where T : class
                    where U : class => 0;
            }↑
            """,
            """
            class C
            {
                int M<T, U>()
                    where T : class
                    where U : class
                    => 0;
            }
            """
        );

    [Test]
    public Task Fix_requires_leading_arrow_after_constraint_expansion_due_to_split_modifiers() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                private
                    static string M<T>() where T : class => string.Empty;
            }↑
            """,
            """
            class C
            {
                private
                    static string M<T>()
                        where T : class
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_moves_trailing_lone_arrow_onto_expression_line_across_constraint_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                int M<T>()
                    where T : class =>


                    0;
            }↑
            """,
            """
            class C
            {
                int M<T>()
                    where T : class
                    => 0;
            }
            """
        );

    [Test]
    public Task Fix_uses_two_space_body_baseline_for_required_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class C
                {
                  private static int
                    M<T>()
                      where T : class => 0;
                }↑
                """,
                """
                class C
                {
                  private static int
                    M<T>()
                      where T : class
                    => 0;
                }
                """
            );

    [Test]
    public Task Fix_uses_tab_body_baseline_for_required_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("tab")
            .VerifyAsync(
                """
                ↓class C
                {
                	private static int
                		M<T>()
                			where T : class => 0;
                }↑
                """,
                """
                class C
                {
                	private static int
                		M<T>()
                			where T : class
                		=> 0;
                }
                """
            );

    [Test]
    public Task Fix_uses_configured_crlf_when_constraint_section_requires_leading_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓class C\r\n{\r\n    int M<T>()\r\n        where T : class => 0;\r\n}↑",
                "class C\r\n{\r\n    int M<T>()\r\n        where T : class\r\n        => 0;\r\n}"
            );

    [Test]
    public Task Fix_moves_expression_for_width_without_expanding_fitting_inline_constraint_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(33)
            .VerifyAsync(
                """
                ↓class C
                {
                    int M<T>() where T : class => 0;
                }↑
                """,
                """
                class C
                {
                    int M<T>() where T : class =>
                        0;
                }
                """
            );

    [Test]
    public Task Fix_inline_clause_with_multiline_constraint_interior_and_trailing_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    string M<T>() where T : System.Collections.Generic.IEnumerable<
                        int> =>
                        string.Empty;
                }↑
                """,
                """
                class C
                {
                    string M<T>()
                        where T
                            : System.Collections.Generic.IEnumerable<
                        int>
                        => string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_replaces_equal_length_wrong_style_leading_arrow_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("tab")
            .VerifyAsync(
                """
                ↓class C
                {
                	int M()
                  => 0;
                }↑
                """,
                """
                class C
                {
                	int M()
                		=> 0;
                }
                """
            );

    [Test]
    public Task Fix_replaces_equal_length_wrong_style_standalone_semicolon_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("tab")
            .VerifyAsync(
                """
                ↓class C
                {
                	int M() =>
                		0 // explanation
                 ;
                }↑
                """,
                """
                class C
                {
                	int M() =>
                		0 // explanation
                	;
                }
                """
            );

    [Test]
    public Task Fix_normalizes_owned_arrow_and_semicolon_endings_to_crlf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓class C\r\n{\r\n    int M()\n        => // arrow\n        0 // value\n        ;\r\n}↑",
                "class C\r\n{\r\n    int M()\r\n        => // arrow\r\n            0 // value\r\n    ;\r\n}"
            );

    [Test]
    public Task Fix_normalizes_owned_arrow_and_semicolon_endings_to_cr() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓class C\r{\r    int M()\n        => // arrow\n        0 // value\n        ;\r}↑",
                "class C\r{\r    int M()\r        => // arrow\r            0 // value\r    ;\r}"
            );

    [Test]
    public Task Fix_normalizes_owned_arrow_and_semicolon_endings_to_lf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C\n{\n    int M()\r\n        => // arrow\r\n        0 // value\r\n        ;\n}↑",
                """
                class C
                {
                    int M()
                        => // arrow
                            0 // value
                    ;
                }
                """
            );

    [Test]
    public Task Fix_preserves_multiline_comment_endings_when_separating_expression_below_it() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C\n{\n    int M()\n        => /* explanation\r\n unchanged */ 0;\n}↑",
                "class C\n{\n    int M()\n        => /* explanation\r\n unchanged */\n            0;\n}"
            );

    [Test]
    public Task Fix_preserves_literal_endings_when_moving_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C\n{\n    string M() => @\"first\r\n last\";\n}↑",
                "class C\n{\n    string M() =>\n        @\"first\r\n last\";\n}"
            );

    [Test]
    public Task Fix_joins_leading_arrow_and_composes_lambda_block_internals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓class C
            {
                System.Func<int> M()
                    =>

                () => {
             return 1;
            };
            }↑
            """,
            """
            class C
            {
                System.Func<int> M()
                    => () => {
                        return 1;
                    };
            }
            """
        );

    [Test]
    public Task Fix_joins_leading_arrow_without_changing_raw_literal_contents() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """"
            ↓class C
            {
                string M()
                    =>
                """
              first

              last
              """;
            }↑
            """",
            """"
            class C
            {
                string M()
                    => """
              first

              last
              """;
            }
            """"
        );

    [Test]
    public Task Fix_infers_cr_endings_for_introduced_expression_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            "↓class C\r{\r    string M() => @\"first\r\nlast\";\r}↑",
            "class C\r{\r    string M() =>\r        @\"first\r\nlast\";\r}"
        );

    [Test]
    public Task Fix_measures_width_after_correcting_header_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                ↓class C
                {
                int M() => 0;
                }↑
                """,
                """
                class C
                {
                    int M() =>
                        0;
                }
                """
            );

    [Test]
    public Task Fix_keeps_expression_inline_when_corrected_indentation_satisfies_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(17)
            .VerifyAsync(
                """
                ↓class C
                {
                        int M() => 0;
                }↑
                """,
                """
                class C
                {
                    int M() => 0;
                }
                """
            );

    [Test]
    public Task Fix_includes_preserved_inline_tabs_in_expression_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(19)
            .VerifyAsync(
                """
                ↓class C
                {
                    int M()	=> 0;
                }↑
                """,
                """
                class C
                {
                    int M()	=>
                        0;
                }
                """
            );

    [Test]
    public Task No_diagnostic_when_tab_expanded_expression_width_equals_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    int M()	=> 0;
                }
                """
            );

    [Test]
    public Task Fix_counts_custom_tab_width_in_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(2)
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓class C
                {
                	int M() => 0; //	x
                }↑
                """,
                """
                class C
                {
                	int M() =>
                		0; //	x
                }
                """
            );

    [Test]
    public Task Fix_counts_utf16_units_in_expression_line_suffix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(21)
            .VerifyAsync(
                """
                ↓class C
                {
                    int M() => 0; //😀
                }↑
                """,
                """
                class C
                {
                    int M() =>
                        0; //😀
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_overlong_leading_arrow_with_inline_expression() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    string M()
                        =>   "An indivisible long expression";
                }
                """
            );

    [Test]
    public Task Fix_preserves_disabled_expression_after_leading_arrow_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                ↓class C
                {
                    int M()
                        =>

                #if FIRST

                1
                #else
                  2  /* disabled */
                #endif
                        ;
                }↑
                """,
                """
                class C
                {
                    int M()
                        =>
                #if FIRST
                            1
                #else
                  2  /* disabled */
                #endif
                    ;
                }
                """
            );

    [Test]
    public Task Fix_preserves_disabled_expression_after_leading_arrow_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓class C
                {
                    int M()
                        =>

                #if FIRST

                1
                #else
                  2  /* active */
                #endif
                        ;
                }↑
                """,
                """
                class C
                {
                    int M()
                        =>
                #if FIRST

                1
                #else
                            2  /* active */
                #endif
                    ;
                }
                """
            );

    [Test]
    public Task Fix_normalizes_owned_endings_while_preserving_disabled_expression_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "↓class C\r\n{\r\n\tint M()\r\n  =>\r\n#if FIRST\r\n\r\n  1\r#else\r\n\r\n  2\t/* branch */\r\n#endif\r\n ;\r\n}↑",
                "class C\r\n{\r\n\tint M()\n\t\t=>\n#if FIRST\r\n\t\t\t1\n#else\r\n\r\n  2\t/* branch */\r\n#endif\r\n\t;\r\n}"
            );

    [Test]
    public Task Fix_normalizes_owned_endings_while_preserving_disabled_expression_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols()
            .VerifyAsync(
                "↓class C\r\n{\r\n\tint M()\r\n  =>\r\n#if FIRST\r\n\r\n  1\r#else\r\n\r\n  2\t/* branch */\r\n#endif\r\n ;\r\n}↑",
                "class C\r\n{\r\n\tint M()\n\t\t=>\n#if FIRST\r\n\r\n  1\r#else\r\n\t\t\t2\t/* branch */\n#endif\r\n\t;\r\n}"
            );
}

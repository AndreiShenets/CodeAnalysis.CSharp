using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.MethodDeclaration.Body;

public class Tests
{
    [Test]
    public Task Fix_method_relocation_satisfies_comment_only_width_without_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() { /* short */ }↑
                }
                """,
                """
                class C
                {
                    void M()
                    { /* short */ }
                }
                """
            );

    [Test]
    public Task Fix_block_uses_corrected_first_header_baseline_after_attributes_and_detached_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓[System.Obsolete]
                public
                void M<T>
                (T value)
                where T : class ↓{ return; }↑↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    public
                        void M<T>
                        (T value)
                            where T : class
                    {
                        return;
                    }
                }
                """
            );

    [Test]
    public Task Fix_parameter_chopping_block_and_argument_normalization_complete_in_one_application() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓public void M↓(int first, int second)↑ ↓ASCA0001↓{ System.Console.WriteLine↓(first + second)↑; }↑↑
                }
                """,
                """
                class C
                {
                    public void M(
                        int first,
                        int second
                    )
                    {
                        System.Console.WriteLine(
                            first + second
                        );
                    }
                }
                """
            );

    [Test]
    public Task Fix_body_movement_satisfies_width_without_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                class C
                {
                    ↓void Method(int value) { }↑
                }
                """,
                """
                class C
                {
                    void Method(int value)
                    { }
                }
                """
            );

    [Test]
    public Task Fix_deindents_standalone_body_comment_and_clamps_short_interior_prefixes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓void M()
                        /* body
                          nested
              clamp
            zero
                        */
                        { }↑
            }
            """,
            """
            class C
            {
                void M()
                /* body
                  nested
            clamp
            zero
                */
                { }
            }
            """
        );

    [Test]
    public Task Fix_preserves_comment_interiors_when_equal_visual_width_prefix_changes_to_spaces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentSize(3)
            .VerifyAsync(
                """
                class C
                {
                   ↓void M()
                	/* body
                	  nested
                	*/
                   { }↑
                }
                """,
                """
                class C
                {
                   void M()
                   /* body
                	  nested
                	*/
                   { }
                }
                """
            );

    [Test]
    public Task Fix_block_and_arguments_preserves_comments_directives_and_literal_with_custom_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                class C
                {
                  ↓ASCA0001↓void M()  // header

                #pragma warning disable CS0618

                /* body
                   keep exactly */

                      ↓ASCA0001↓{
                 System.Console.WriteLine↓(@"literal
                  unchanged")↑;


                       return;
                     }↑↑


                  void N() { }
                }
                """,
                """
                class C
                {
                  void M()  // header
                #pragma warning disable CS0618
                  /* body
                     keep exactly */
                  {
                    System.Console.WriteLine(
                      @"literal
                  unchanged"
                    );


                    return;
                  }


                  void N() { }
                }
                """
            );

    [Test]
    public Task Fix_keeps_adjacent_header_comments_together_when_moving_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓void M() /* header
             unchanged */ /* still header */ { }↑
            }
            """,
            """
            class C
            {
                void M() /* header
             unchanged */ /* still header */
                { }
            }
            """
        );

    [Test]
    public Task Fix_uses_nested_declaration_baseline_for_block_and_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                namespace Outer
                {
                    namespace Inner
                    {
                        class C
                        {
                            class Nested
                            {
                                ↓ASCA0001↓void
                                    M<T>()
                                        where T : class
                        ↓ASCA0001↓{
                    System.Console.WriteLine↓(
                        "unchanged"
                    )↑;
                                }↑↑
                            }
                        }
                    }
                }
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
                                void
                                    M<T>()
                                        where T : class
                                {
                                    System.Console.WriteLine(
                                        "unchanged"
                                    );
                                }
                            }
                        }
                    }
                }
                """
            );

    [Test]
    public Task Not_diagnostic_if_empty() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T>(T param1, T param2) { }
            }
            """
        );

    [Test]
    public Task Not_diagnostic_if_empty_with_single_type_parameter_constraint_on_same_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T>(T param1, T param2) where T : class { }
            }
            """
        );

    [Test]
    public Task Fix_compact_body_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2)
                    where T : class { }↑
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2)
                    where T : class
                { }
            }
            """
        );

    [Test]
    public Task Not_diagnostic_if_empty_with_two_type_parameter_constraints_on_same_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T, T1>(T param1, T param2) where T : class where T1 : class { }
            }
            """
        );

    [Test]
    public Task Fix_compact_body_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T, T1>(T param1, T param2)
                    where T : class
                    where T1 : class { }↑
            }
            """,
            """
            class C
            {
                private static void M<T, T1>(T param1, T param2)
                    where T : class
                    where T1 : class
                { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_if_properly_formatted() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T>(T param1, T param2)
                {
                }
            }
            """
        );

    [Test]
    public Task No_diagnostic_if_properly_formatted_with_single_type_parameter_constraint_on_same_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T>(T param1, T param2) where T : class
                {
                }
            }
            """
        );

    [Test]
    public Task No_diagnostic_if_properly_formatted_with_single_type_parameter_constraint_on_new_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T>(T param1, T param2)
                    where T : class
                {
                }
            }
            """
        );

    [Test]
    public Task No_diagnostic_if_properly_formatted_with_two_type_parameter_constraints_on_same_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T, T1>(T param1, T param2) where T : class where T1 : class
                {
                }
            }
            """
        );

    [Test]
    public Task No_diagnostic_if_properly_formatted_with_two_type_parameter_constraints_on_new_lines() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T, T1>(T param1, T param2)
                    where T : class
                    where T1 : class
                {
                }
            }
            """
        );

    [Test]
    public Task Fix_if_not_empty() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓private static void M<T>(T param1, T param2) ↓{ Do(); }↑↑

                    static void Do() { }
                }
                """,
                """
                class C
                {
                    private static void M<T>(T param1, T param2)
                    {
                        Do();
                    }

                    static void Do() { }
                }
                """
            );

    [Test]
    public Task Fix_if_not_empty_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓private static void M<T>(T param1, T param2) where T : class ↓{ Do(); }↑↑

                    static void Do() { }
                }
                """,
                """
                class C
                {
                    private static void M<T>(T param1, T param2) where T : class
                    {
                        Do();
                    }

                    static void Do() { }
                }
                """
            );

    [Test]
    public Task Fix_if_not_empty_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓private static void M<T>(T param1, T param2)
                        where T : class ↓{ Do(); }↑↑

                    static void Do() { }
                }
                """,
                """
                class C
                {
                    private static void M<T>(T param1, T param2)
                        where T : class
                    {
                        Do();
                    }

                    static void Do() { }
                }
                """
            );

    [Test]
    public Task Fix_if_not_empty_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓private static void M<T, T1>(T param1, T param2) where T : class where T1 : class ↓{ Do(); }↑↑

                    static void Do() { }
                }
                """,
                """
                class C
                {
                    private static void M<T, T1>(T param1, T param2) where T : class where T1 : class
                    {
                        Do();
                    }

                    static void Do() { }
                }
                """
            );

    [Test]
    public Task Fix_if_not_empty_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓private static void M<T, T1>(T param1, T param2)
                        where T : class
                        where T1 : class ↓{ Do(); }↑↑

                    static void Do() { }
                }
                """,
                """
                class C
                {
                    private static void M<T, T1>(T param1, T param2)
                        where T : class
                        where T1 : class
                    {
                        Do();
                    }

                    static void Do() { }
                }
                """
            );

    [Test]
    public Task Fix_if_open_brace_leading_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2)/*multi
                line*/{ }↑

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2)/*multi
                line*/
                { }

                static void Do() { }
            }
            """
        );

    [Test]
    public Task Fix_if_open_brace_leading_comment_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2) where T : class/*multi
                line*/{ }↑

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2) where T : class/*multi
                line*/
                { }

                static void Do() { }
            }
            """
        );

    [Test]
    public Task Fix_if_open_brace_leading_comment_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2)
                    where T : class/*multi
                line*/{ }↑

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2)
                    where T : class/*multi
                line*/
                { }

                static void Do() { }
            }
            """
        );

    [Test]
    public Task Fix_if_open_brace_leading_comment_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T, T1>(T param1, T param2) where T : class where T1 : class/*multi
                line*/{ }↑

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T, T1>(T param1, T param2) where T : class where T1 : class/*multi
                line*/
                { }

                static void Do() { }
            }
            """
        );

    [Test]
    public Task Fix_if_open_brace_leading_comment_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T, T1>(T param1, T param2)
                    where T : class
                    where T1 : class/*multi
                line*/{ }↑

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T, T1>(T param1, T param2)
                    where T : class
                    where T1 : class/*multi
                line*/
                { }

                static void Do() { }
            }
            """
        );

    [Test]
    public Task Fix_if_open_brace_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓private static void M<T>(T param1, T param2) ↓{/*multi
                    line*/ }↑↑

                    static void Do() { }
                }
                """,
                """
                class C
                {
                    private static void M<T>(T param1, T param2)
                    {/*multi
                    line*/
                    }

                    static void Do() { }
                }
                """
            );

    [Test]
    public Task Fix_if_open_brace_trailing_comment_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓private static void M<T>(T param1, T param2) where T : class ↓{/*multi
                    line*/ }↑↑

                    static void Do() { }
                }
                """,
                """
                class C
                {
                    private static void M<T>(T param1, T param2) where T : class
                    {/*multi
                    line*/
                    }

                    static void Do() { }
                }
                """
            );

    [Test]
    public Task Fix_if_open_brace_trailing_comment_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓private static void M<T>(T param1, T param2)
                        where T : class ↓{/*multi
                    line*/ }↑↑

                    static void Do() { }
                }
                """,
                """
                class C
                {
                    private static void M<T>(T param1, T param2)
                        where T : class
                    {/*multi
                    line*/
                    }

                    static void Do() { }
                }
                """
            );

    [Test]
    public Task Fix_if_open_brace_trailing_comment_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓private static void M<T, T1>(T param1, T param2) where T : class where T1 : class ↓{/*multi
                    line*/ }↑↑

                    static void Do() { }
                }
                """,
                """
                class C
                {
                    private static void M<T, T1>(T param1, T param2) where T : class where T1 : class
                    {/*multi
                    line*/
                    }

                    static void Do() { }
                }
                """
            );

    [Test]
    public Task Fix_if_open_brace_trailing_comment_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓private static void M<T, T1>(T param1, T param2)
                        where T : class
                        where T1 : class ↓{/*multi
                    line*/ }↑↑

                    static void Do() { }
                }
                """,
                """
                class C
                {
                    private static void M<T, T1>(T param1, T param2)
                        where T : class
                        where T1 : class
                    {/*multi
                    line*/
                    }

                    static void Do() { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_if_close_brace_trailing_multiline_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T>(T param1, T param2) { } /*multi
            line*/

                static void Do() { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_if_close_brace_trailing_multiline_comment_with_single_type_parameter_constraint_on_same_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T>(T param1, T param2) where T : class { } /*multi
            line*/

                static void Do() { }
            }
            """
        );

    [Test]
    public Task Fix_if_close_brace_trailing_multiline_comment_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2)
                    where T : class { }↑ /*multi
            line*/

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2)
                    where T : class
                { } /*multi
            line*/

                static void Do() { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_if_close_brace_trailing_multiline_comment_with_two_type_parameter_constraints_on_same_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T, T1>(T param1, T param2) where T : class where T1 : class { } /*multi
            line*/

                static void Do() { }
            }
            """
        );

    [Test]
    public Task Fix_if_close_brace_trailing_multiline_comment_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T, T1>(T param1, T param2)
                    where T : class
                    where T1 : class { }↑ /*multi
            line*/

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T, T1>(T param1, T param2)
                    where T : class
                    where T1 : class
                { } /*multi
            line*/

                static void Do() { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_if_close_brace_trailing_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T>(T param1, T param2) { } // comment

                static void Do() { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_if_close_brace_trailing_comment_with_single_type_parameter_constraint_on_same_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T>(T param1, T param2) where T : class { } // comment

                static void Do() { }
            }
            """
        );

    [Test]
    public Task Fix_compact_body_with_trailing_comment_and_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2)
                    where T : class { }↑ // comment

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2)
                    where T : class
                { } // comment

                static void Do() { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_if_close_brace_trailing_comment_with_two_type_parameter_constraints_on_same_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T, T1>(T param1, T param2) where T : class where T1 : class { } // comment

                static void Do() { }
            }
            """
        );

    [Test]
    public Task Fix_compact_body_with_trailing_comment_and_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T, T1>(T param1, T param2)
                    where T : class
                    where T1 : class { }↑ // comment

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T, T1>(T param1, T param2)
                    where T : class
                    where T1 : class
                { } // comment

                static void Do() { }
            }
            """
        );

    [Test]
    public Task Fix_when_max_length_exceeded() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓private static void M<T>(T param1, T param2) { }↑
                }
                """,
                """
                class C
                {
                    private static void M<T>(T param1, T param2)
                    { }
                }
                """
            );

    [Test]
    public Task Fix_when_max_length_exceeded_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓private static void M<T>(T param1, T param2) where T : class { }↑
                }
                """,
                """
                class C
                {
                    private static void M<T>(T param1, T param2)
                        where T : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_when_max_length_exceeded_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓private static void M<T, T1>↓(T param1, T param2)↑ where T : class where T1 : class { }↑
                }
                """,
                """
                class C
                {
                    private static void M<T, T1>(
                        T param1,
                        T param2
                    )
                        where T : class
                        where T1 : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_moves_body_for_width_without_expanding_fitting_two_clause_constraint_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(52)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T, U>() where T : class where U : class { }↑
                }
                """,
                """
                class C
                {
                    void M<T, U>() where T : class where U : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_when_max_length_exceeded_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓private static void M<T, T1>↓(T param1, T param2)↑
                        where T : class
                        where T1 : class { }↑
                }
                """,
                """
                class C
                {
                    private static void M<T, T1>(
                        T param1,
                        T param2
                    )
                        where T : class
                        where T1 : class
                    { }
                }
                """
            );

    [Test]
    public Task Fix_when_partially_formatted_close_brace_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2) {
                }↑
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2)
                {
                }
            }
            """
        );

    [Test]
    public Task Fix_when_partially_formatted_close_brace_on_new_line_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2) where T : class {
                }↑
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2) where T : class
                {
                }
            }
            """
        );

    [Test]
    public Task Fix_when_partially_formatted_close_brace_on_new_line_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2)
                    where T : class {
                }↑
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2)
                    where T : class
                {
                }
            }
            """
        );

    [Test]
    public Task Fix_when_partially_formatted_close_brace_on_new_line_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T, T1>(T param1, T param2) where T : class where T1 : class {
                }↑
            }
            """,
            """
            class C
            {
                private static void M<T, T1>(T param1, T param2) where T : class where T1 : class
                {
                }
            }
            """
        );

    [Test]
    public Task Fix_when_partially_formatted_close_brace_on_new_line_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T, T1>(T param1, T param2)
                    where T : class
                    where T1 : class {
                }↑
            }
            """,
            """
            class C
            {
                private static void M<T, T1>(T param1, T param2)
                    where T : class
                    where T1 : class
                {
                }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_compact_body_on_new_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T>(T param1, T param2)
                { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_compact_body_on_new_line_with_single_type_parameter_constraint_on_same_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T>(T param1, T param2) where T : class
                { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_compact_body_on_new_line_with_single_type_parameter_constraint_on_new_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T>(T param1, T param2)
                    where T : class
                { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_compact_body_on_new_line_with_two_type_parameter_constraints_on_same_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T, T1>(T param1, T param2) where T : class where T1 : class
                { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_compact_body_on_new_line_with_two_type_parameter_constraints_on_new_lines() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T, T1>(T param1, T param2)
                    where T : class
                    where T1 : class
                { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_compact_body_without_inner_space() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M() {}
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_compact_body_without_inner_space_on_new_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {}
            }
            """
        );

    [Test]
    public Task Fix_when_split_modifiers_require_compact_body_below_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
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
    public Task Fix_when_newlined_constraint_requires_compact_body_below_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓void M<T>()
                    where T : class { }↑
            }
            """,
            """
            class C
            {
                void M<T>()
                    where T : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_body_is_indented_relative_to_continued_name_instead_of_first_token() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓void
                    M<T, U>()
                        where T : class
                        where U : class
                        { }↑
            }
            """,
            """
            class C
            {
                void
                    M<T, U>()
                        where T : class
                        where U : class
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_both_body_braces_are_under_indented() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓void M()
                ↓{
                  }↑↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                    }
                }
                """
            );

    [Test]
    public Task No_diagnostic_when_body_has_no_preceding_space() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(){}
            }
            """
        );

    [Test]
    public Task No_diagnostic_when_unspaced_compact_body_fits_width_exactly() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(15)
            .VerifyAsync(
                """
                class C
                {
                    void M(){ }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_unspaced_method_body_when_only_class_prefix_exceeds_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(19)
            .VerifyAsync(
                """
                class C { void M(){} }
                """
            );

    [Test]
    public Task No_diagnostic_when_body_has_excess_preceding_space() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M() 	  { }
            }
            """
        );

    [Test]
    public Task Fix_when_one_blank_line_precedes_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓void M()

                { }↑
            }
            """,
            """
            class C
            {
                void M()
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_multiple_blank_lines_precede_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓void M()


                { }↑
            }
            """,
            """
            class C
            {
                void M()
                { }
            }
            """
        );

    [Test]
    public Task Fix_when_whitespace_only_lines_precede_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓void M()
             	
            	
                { }↑
            }
            """,
            """
            class C
            {
                void M()
                { }
            }
            """
        );

    [Test]
    public Task Fix_preserves_comments_while_removing_body_boundary_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓void M() // header

            // body

            /* explanation

             unchanged */

            { }↑
            }
            """,
            """
            class C
            {
                void M() // header
                // body
                /* explanation

                 unchanged */
                { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_single_line_header_comment_before_compact_body() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M() /* header */ { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_single_line_comment_only_body() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M() { /* explanation */ }
            }
            """
        );

    [Test]
    public Task Fix_moves_multiline_comment_only_body_preserving_attached_comment_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓void M() ↓{ /* explanation

                 unchanged */ }↑↑
                }
                """,
                """
                class C
                {
                    void M()
                    { /* explanation

                 unchanged */
                    }
                }
                """
            );

    [Test]
    public Task Fix_multiline_comment_only_body_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    ↓{

                // explanation

                  }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        // explanation
                    }
                }
                """
            );

    [Test]
    public Task Fix_multiline_empty_body_interior_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    ↓{


                 }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                    }
                }
                """
            );

    [Test]
    public Task Fix_statement_on_open_brace_line_when_body_start_is_correct() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    ↓{ return; // statement
                  }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        return; // statement
                    }
                }
                """
            );

    [Test]
    public Task Fix_moves_body_and_separates_multiple_statement_starts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓void M() ↓{ int value = 0; value++; }↑↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        int value = 0;
                        value++;
                    }
                }
                """
            );

    [Test]
    public Task Fix_preserves_nested_statement_literal_and_statement_grouping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓void M() ↓ASCA0001↓{

                string value = @"first
                  last";


                  if (value.Length > 0) ↓{
                 System.Console.WriteLine(value);
                            }↑

                   }↑↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        string value = @"first
                  last";


                        if (value.Length > 0) {
                            System.Console.WriteLine(value);
                        }
                    }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_single_line_comment_after_body() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M() {} /* explanation */
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_unspaced_compact_body_with_attached_multiline_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M() {} /* explanation
             unchanged */
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_exterior_multiline_comment_after_body() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M() { }
                /* exterior
                   comment */
                void N() { }
            }
            """
        );

    [Test]
    public Task Fix_preserves_excluded_trivia_and_adjacent_members_when_indenting_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                /// <summary>Does nothing.</summary>
                ↓[System.Obsolete]

                public void M()
             {
                }↑


                /* exterior
                   comment */
                [System.Obsolete]
                void N() { }
            }
            """,
            """
            class C
            {
                /// <summary>Does nothing.</summary>
                [System.Obsolete]

                public void M()
                {
                }


                /* exterior
                   comment */
                [System.Obsolete]
                void N() { }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_body_with_attached_multiline_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M() { } /* first */ /* attached
                   comment */

                void N() { } // trailing
                /* exterior
                   comment */
                void O() { }
            }
            """
        );

    [Test]
    public Task Fix_preserves_attribute_placement_and_adjacent_member_trivia_when_moving_body_for_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(21)
            .VerifyAsync(
                """
                class C
                {

                    /// <summary>
                    /// Does nothing.
                    /// </summary>
                    ↓[System.Obsolete]

                    public void M() { }↑


                    /// <summary>Another member.</summary>
                    [System.Obsolete]
                    void N() { }

                }
                """,
                """
                class C
                {

                    /// <summary>
                    /// Does nothing.
                    /// </summary>
                    [System.Obsolete]

                    public void M()
                    { }


                    /// <summary>Another member.</summary>
                    [System.Obsolete]
                    void N() { }

                }
                """
            );

    [Test]
    public Task Fix_overlong_body_with_attached_multiline_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(15)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() { }↑ /* c
                       comment */
                }
                """,
                """
                class C
                {
                    void M()
                    { } /* c
                       comment */
                }
                """
            );

    [Test]
    public Task Fix_removes_body_boundary_gaps_without_moving_directives() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓void M()

            #region Body

            #pragma warning disable CS0618

                { }↑
            #endregion
            }
            """,
            """
            class C
            {
                void M()
            #region Body
            #pragma warning disable CS0618
                { }
            #endregion
            }
            """
        );

    [Test]
    public Task Fix_preserves_disabled_body_text_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithPreprocessorSymbols("BODY")
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                #if BODY

                { }↑
                #else
                 {  return;  }
                #endif
                }
                """,
                """
                class C
                {
                    void M()
                #if BODY
                    { }
                #else
                 {  return;  }
                #endif
                }
                """
            );

    [Test]
    public Task Fix_preserves_disabled_body_text_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓void M()
                #if BODY

                { }
                #else
                 ↓{  return;  }↑↑
                #endif
                }
                """,
                """
                class C
                {
                    void M()
                #if BODY

                { }
                #else
                    {
                        return;
                    }
                #endif
                }
                """
            );

    [Test]
    public Task Fix_uses_tab_body_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("tab")
            .VerifyAsync(
                """
                class C
                {
                	↓void M()
                 { }↑
                }
                """,
                """
                class C
                {
                	void M()
                	{ }
                }
                """
            );

    [Test]
    public Task Fix_introduces_crlf_body_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                """
                class C
                {
                    ↓ASCA0001↓void M() ↓{ return; }↑↑
                }
                """,
                "class C\n{\n    void M()\r\n    {\r\n        return;\r\n    }\n}"
            );

    [Test]
    public Task No_diagnostic_for_mixed_body_boundary_endings_without_configuration() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            "class C\r\n{\n    void M()\n    { }\n}"
        );

    [Test]
    public Task Fix_introduces_cr_body_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "class C\r\n{\r\n    ↓ASCA0001↓void M() ↓{ return; }↑↑\r\n}",
                "class C\r\n{\r\n    void M()\r    {\r        return;\r    }\r\n}"
            );

    [Test]
    public Task Fix_introduces_lf_body_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "class C\r{\r    ↓ASCA0001↓void M() ↓{ return; }↑↑\r}",
                "class C\r{\r    void M()\n    {\n        return;\n    }\r}"
            );

    [Test]
    public Task Fix_normalizes_existing_body_boundary_to_crlf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    { }↑
                }
                """,
                "class C\n{\n    void M()\r\n    { }\n}"
            );

    [Test]
    public Task Fix_normalizes_existing_body_boundary_to_cr() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithEndOfLine("cr")
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    { }↑
                }
                """,
                "class C\n{\n    void M()\r    { }\n}"
            );

    [Test]
    public Task Fix_infers_first_line_ending_for_body_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "class C\r\n{\n    ↓ASCA0001↓void M() ↓{ return; }↑↑\n}",
                "class C\r\n{\n    void M()\r\n    {\r\n        return;\r\n    }\n}"
            );

    [Test]
    public Task Fix_infers_line_ending_when_configuration_is_invalid() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "class C\r{\r    ↓ASCA0001↓void M() ↓{ return; }↑↑\r}",
                "class C\r{\r    void M()\r    {\r        return;\r    }\r}"
            );

    [Test]
    public Task Fix_normalizes_block_owned_endings_when_boundary_ending_is_configured() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "class C\n{\n    ↓ASCA0001↓void M()\r\n    ↓{\r\n return;\r\n }↑↑\n}",
                """
                class C
                {
                    void M()
                    {
                        return;
                    }
                }
                """
            );
    [Test]
    public Task Fix_uses_lf_when_source_has_no_line_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "class C { ↓ASCA0001↓void M() ↓{ return; }↑↑ }",
                """
                class C { void M()
                {
                    return;
                } }
                """
            );

    [Test]
    public Task Fix_uses_lf_when_source_has_no_line_endings_and_configuration_is_invalid() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "class C { ↓ASCA0001↓void M() ↓{ return; }↑↑ }",
                """
                class C { void M()
                {
                    return;
                } }
                """
            );

    [Test]
    public Task Fix_uses_custom_body_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                class C
                {
                  ↓void M()
                        { }↑
                }
                """,
                """
                class C
                {
                  void M()
                  { }
                }
                """
            );

    [Test]
    public Task Fix_moves_compact_body_without_inner_space_for_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(14)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() {}↑
                }
                """,
                """
                class C
                {
                    void M()
                    {}
                }
                """
            );
}

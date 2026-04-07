using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.MethodDeclaration.Body;

public class Tests
{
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
    public Task Not_diagnostic_if_empty_with_single_type_parameter_constraint_on_new_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T>(T param1, T param2)
                    where T : class { }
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
    public Task Not_diagnostic_if_empty_with_two_type_parameter_constraints_on_new_lines() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T, T1>(T param1, T param2)
                    where T : class
                    where T1 : class { }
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
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2) { Do(); }↑

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2) 
                { Do(); 
                }

                static void Do() { }
            }
            """
        );

    [Test]
    public Task Fix_if_not_empty_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2) where T : class { Do(); }↑

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2) where T : class 
                { Do(); 
                }

                static void Do() { }
            }
            """
        );

    [Test]
    public Task Fix_if_not_empty_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2)
                    where T : class { Do(); }↑

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2)
                    where T : class 
                { Do(); 
                }

                static void Do() { }
            }
            """
        );

    [Test]
    public Task Fix_if_not_empty_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T, T1>(T param1, T param2) where T : class where T1 : class { Do(); }↑

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T, T1>(T param1, T param2) where T : class where T1 : class 
                { Do(); 
                }

                static void Do() { }
            }
            """
        );

    [Test]
    public Task Fix_if_not_empty_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T, T1>(T param1, T param2)
                    where T : class
                    where T1 : class { Do(); }↑

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T, T1>(T param1, T param2)
                    where T : class
                    where T1 : class 
                { Do(); 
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
                { 
                }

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
                { 
                }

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
                { 
                }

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
                { 
                }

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
                { 
                }

                static void Do() { }
            }
            """
        );

    [Test]
    public Task Fix_if_open_brace_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2) {/*multi
                line*/ }↑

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
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2) where T : class {/*multi
                line*/ }↑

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
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2)
                    where T : class {/*multi
                line*/ }↑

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
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T, T1>(T param1, T param2) where T : class where T1 : class {/*multi
                line*/ }↑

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
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T, T1>(T param1, T param2)
                    where T : class
                    where T1 : class {/*multi
                line*/ }↑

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

    // Fix_if_not_close_brace_leading_comment is not possible because
    // either all method declaration is multiline 
    // or trivial is connected to the open brace as trailing

    [Test]
    public Task Fix_if_close_brace_trailing_multiline_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2) { }↑ /*multi
            line*/

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2) 
                { 
                } /*multi
            line*/

                static void Do() { }
            }
            """
        );

    [Test]
    public Task Fix_if_close_brace_trailing_multiline_comment_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2) where T : class { }↑ /*multi
            line*/

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2) where T : class 
                { 
                } /*multi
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
                { 
                } /*multi
            line*/

                static void Do() { }
            }
            """
        );

    [Test]
    public Task Fix_if_close_brace_trailing_multiline_comment_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T, T1>(T param1, T param2) where T : class where T1 : class { }↑ /*multi
            line*/

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T, T1>(T param1, T param2) where T : class where T1 : class 
                { 
                } /*multi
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
                { 
                } /*multi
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
    public Task No_diagnostic_if_close_brace_trailing_comment_with_single_type_parameter_constraint_on_new_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T>(T param1, T param2)
                    where T : class { } // comment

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
    public Task No_diagnostic_if_close_brace_trailing_comment_with_two_type_parameter_constraints_on_new_lines() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T, T1>(T param1, T param2)
                    where T : class
                    where T1 : class { } // comment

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
                    { 
                    }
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
                    private static void M<T>(T param1, T param2) where T : class 
                    { 
                    }
                }
                """
            );

    [Test]
    public Task Fix_when_max_length_exceeded_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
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
                    { 
                    }
                }
                """
            );

    [Test]
    public Task Fix_when_max_length_exceeded_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓private static void M<T, T1>(T param1, T param2) where T : class where T1 : class { }↑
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
    public Task Fix_when_max_length_exceeded_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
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
                    { 
                    }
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
    public Task Fix_when_partially_formatted_open_brace_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2)
                { }↑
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
    public Task Fix_when_partially_formatted_open_brace_on_new_line_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2) where T : class
                { }↑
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
    public Task Fix_when_partially_formatted_open_brace_on_new_line_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2)
                    where T : class
                { }↑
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
    public Task Fix_when_partially_formatted_open_brace_on_new_line_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T, T1>(T param1, T param2) where T : class where T1 : class
                { }↑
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
    public Task Fix_when_partially_formatted_open_brace_on_new_line_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T, T1>(T param1, T param2)
                    where T : class
                    where T1 : class
                { }↑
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
}

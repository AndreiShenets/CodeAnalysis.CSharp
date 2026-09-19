using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.MethodDeclaration.ExpressionBody;

public class Tests
{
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
    public Task No_diagnostic_for_canonical_expression_body_with_single_type_parameter_constraint_on_new_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest<T>()
                    where T : class => string.Empty;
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
    public Task No_diagnostic_for_canonical_expression_body_with_two_type_parameter_constraints_on_new_lines() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest<T, T1>()
                    where T : class
                    where T1 : class => string.Empty;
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
    public Task No_diagnostic_for_canonical_expression_body_with_single_line_comment_with_single_type_parameter_constraint_on_new_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest<T>()
                    where T : class => string.Empty; // Comment
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_expression_body_with_single_line_comment_with_two_type_parameter_constraints_on_same_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest<T, T1>() where T : class where T1 : class => string.Empty; // Comment
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_expression_body_with_single_line_comment_with_two_type_parameter_constraints_on_new_lines() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest<T, T1>()
                    where T : class
                    where T1 : class => string.Empty; // Comment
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
    public Task No_diagnostic_for_canonical_multiline_expression_body_with_single_type_parameter_constraint_on_new_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest<T>()
                    where T : class =>
                    string.Empty;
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
    public Task No_diagnostic_for_canonical_multiline_expression_body_with_two_type_parameter_constraints_on_new_lines() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static string MethodUnderTest<T, T1>()
                    where T : class
                    where T1 : class =>
                    string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_max_line_length_exceeded() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest() => string.Empty;↑
                }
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
                class C
                {
                    ↓private static string MethodUnderTest<T>() where T : class => string.Empty;↑
                }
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
    public Task Fix_when_max_line_length_exceeded_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest<T>()
                        where T : class => string.Empty;↑
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T>()
                        where T : class => 
                        string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest<T, T1>() where T : class where T1 : class => string.Empty;↑
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T, T1>() where T : class where T1 : class => 
                        string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class => string.Empty;↑
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class => 
                        string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_and_arrow_with_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest() => /* trailing */ string.Empty;↑
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest() => /* trailing */ 
                        string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_and_arrow_with_trailing_comment_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest<T>() where T : class => /* trailing */ string.Empty;↑
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T>() where T : class => /* trailing */ 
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
                class C
                {
                    ↓private static string MethodUnderTest<T>()
                        where T : class => /* trailing */ string.Empty;↑
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T>()
                        where T : class => /* trailing */ 
                        string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_and_arrow_with_trailing_comment_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest<T, T1>() where T : class where T1 : class => /* trailing */ string.Empty;↑
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T, T1>() where T : class where T1 : class => /* trailing */ 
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
                class C
                {
                    ↓private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class => /* trailing */ string.Empty;↑
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class => /* trailing */ 
                        string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_in_arrow_trailing_multiline_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest() => /* multiline
                    comment */ string.Empty;↑
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest() => /* multiline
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
                class C
                {
                    ↓private static string MethodUnderTest<T>() where T : class => /* multiline
                    comment */ string.Empty;↑
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T>() where T : class => /* multiline
                    comment */ 
                        string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_in_arrow_trailing_multiline_comment_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest<T>()
                        where T : class => /* multiline
                    comment */ string.Empty;↑
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T>()
                        where T : class => /* multiline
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
                class C
                {
                    ↓private static string MethodUnderTest<T, T1>() where T : class where T1 : class => /* multiline
                    comment */ string.Empty;↑
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T, T1>() where T : class where T1 : class => /* multiline
                    comment */ 
                        string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_in_arrow_trailing_multiline_comment_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class => /* multiline
                    comment */ string.Empty;↑
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class => /* multiline
                    comment */ 
                        string.Empty;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_and_expression_body_has_trailing_multiline_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest() => string.Empty /* multiline
                comment */;↑
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest() => 
                        string.Empty /* multiline
                comment */;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_and_expression_body_has_trailing_multiline_comment_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest<T>() where T : class => string.Empty /* multiline
                comment */;↑
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T>() where T : class => 
                        string.Empty /* multiline
                comment */;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_and_expression_body_has_trailing_multiline_comment_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest<T>()
                        where T : class => string.Empty /* multiline
                comment */;↑
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T>()
                        where T : class => 
                        string.Empty /* multiline
                comment */;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_and_expression_body_has_trailing_multiline_comment_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest<T, T1>() where T : class where T1 : class => string.Empty /* multiline
                comment */;↑
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T, T1>() where T : class where T1 : class => 
                        string.Empty /* multiline
                comment */;
                }
                """
            );

    [Test]
    public Task Fix_when_max_line_length_exceeded_and_expression_body_has_trailing_multiline_comment_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class => string.Empty /* multiline
                comment */;↑
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class => 
                        string.Empty /* multiline
                comment */;
                }
                """
            );

    [Test]
    public Task Fix_when_expression_body_multiline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest() => GetValue(
                        1,
                        2,
                        3
                    );↑

                    static string GetValue(params int[] values) => string.Join(',', values);
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest() => 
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
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest<T>() where T : class => GetValue(
                        1,
                        2,
                        3
                    );↑

                    static string GetValue(params int[] values) => string.Join(',', values);
                }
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
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest<T>()
                        where T : class => GetValue(
                        1,
                        2,
                        3
                    );↑

                    static string GetValue(params int[] values) => string.Join(',', values);
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T>()
                        where T : class => 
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
    public Task Fix_when_expression_body_multiline_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest<T, T1>() where T : class where T1 : class => GetValue(
                        1,
                        2,
                        3
                    );↑

                    static string GetValue(params int[] values) => string.Join(',', values);
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T, T1>() where T : class where T1 : class => 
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
    public Task Fix_when_expression_body_multiline_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class => GetValue(
                        1,
                        2,
                        3
                    );↑

                    static string GetValue(params int[] values) => string.Join(',', values);
                }
                """,
                """
                class C
                {
                    private static string MethodUnderTest<T, T1>()
                        where T : class
                        where T1 : class => 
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
    public Task Fix_when_expression_is_already_on_new_line_but_wrongly_indented() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest() =>
            string.Empty;↑
            }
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
            class C
            {
                ↓private static string MethodUnderTest<T>() where T : class =>
            string.Empty;↑
            }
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
            class C
            {
                ↓private static string MethodUnderTest<T>()
                    where T : class =>
            string.Empty;↑
            }
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>()
                    where T : class =>
                    string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_expression_is_already_on_new_line_but_wrongly_indented_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T, T1>() where T : class where T1 : class =>
            string.Empty;↑
            }
            """,
            """
            class C
            {
                private static string MethodUnderTest<T, T1>() where T : class where T1 : class =>
                    string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_expression_is_already_on_new_line_but_wrongly_indented_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T, T1>()
                    where T : class
                    where T1 : class =>
            string.Empty;↑
            }
            """,
            """
            class C
            {
                private static string MethodUnderTest<T, T1>()
                    where T : class
                    where T1 : class =>
                    string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_is_wrongly_indented() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest()
            => string.Empty;↑
            }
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
            class C
            {
                ↓private static string MethodUnderTest<T>() where T : class
            => string.Empty;↑
            }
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
            class C
            {
                ↓private static string MethodUnderTest<T>()
                    where T : class
            => string.Empty;↑
            }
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
    public Task Fix_when_leading_arrow_is_wrongly_indented_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T, T1>() where T : class where T1 : class
            => string.Empty;↑
            }
            """,
            """
            class C
            {
                private static string MethodUnderTest<T, T1>() where T : class where T1 : class
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_is_wrongly_indented_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T, T1>()
                    where T : class
                    where T1 : class
            => string.Empty;↑
            }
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
    public Task Fix_when_header_has_trailing_multiline_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest() /* multi
            line */=> string.Empty;↑
            }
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
            class C
            {
                ↓private static string MethodUnderTest<T>() where T : class /* multi
            line */=> string.Empty;↑
            }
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
            class C
            {
                ↓private static string MethodUnderTest<T>()
                    where T : class /* multi
            line */=> string.Empty;↑
            }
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
    public Task Fix_when_header_has_trailing_multiline_comment_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T, T1>() where T : class where T1 : class /* multi
            line */=> string.Empty;↑
            }
            """,
            """
            class C
            {
                private static string MethodUnderTest<T, T1>() where T : class where T1 : class /* multi
            line */
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_header_has_trailing_multiline_comment_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T, T1>()
                    where T : class
                    where T1 : class /* multi
            line */=> string.Empty;↑
            }
            """,
            """
            class C
            {
                private static string MethodUnderTest<T, T1>()
                    where T : class
                    where T1 : class /* multi
            line */
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_no_whitespace_before_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest() 
                    =>string.Empty;↑
            }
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
    public Task Fix_when_leading_arrow_no_whitespace_before_expression_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T>() where T : class 
                    =>string.Empty;↑
            }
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
    public Task Fix_when_leading_arrow_no_whitespace_before_expression_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T>()
                    where T : class 
                    =>string.Empty;↑
            }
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
    public Task Fix_when_leading_arrow_no_whitespace_before_expression_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T, T1>() where T : class where T1 : class 
                    =>string.Empty;↑
            }
            """,
            """
            class C
            {
                private static string MethodUnderTest<T, T1>() where T : class where T1 : class 
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_no_whitespace_before_expression_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T, T1>()
                    where T : class
                    where T1 : class 
                    =>string.Empty;↑
            }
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
    public Task Fix_when_leading_arrow_multiple_whitespaces_before_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest() 
                    =>    string.Empty;↑
            }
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
    public Task Fix_when_leading_arrow_multiple_whitespaces_before_expression_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T>() where T : class 
                    =>    string.Empty;↑
            }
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
    public Task Fix_when_leading_arrow_multiple_whitespaces_before_expression_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T>()
                    where T : class 
                    =>    string.Empty;↑
            }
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
    public Task Fix_when_leading_arrow_multiple_whitespaces_before_expression_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T, T1>() where T : class where T1 : class 
                    =>    string.Empty;↑
            }
            """,
            """
            class C
            {
                private static string MethodUnderTest<T, T1>() where T : class where T1 : class 
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_multiple_whitespaces_before_expression_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T, T1>()
                    where T : class
                    where T1 : class 
                    =>    string.Empty;↑
            }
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
    public Task Fix_when_leading_arrow_and_expression_with_leading_multiline_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest()
                    // Arrow leading comment
                    => /* multi
                line */ string.Empty;↑
            }
            """,
            """
            class C
            {
                private static string MethodUnderTest()
                    // Arrow leading comment
                    /* multi
                        line */
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_and_expression_with_leading_multiline_comment_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T>() where T : class
                    // Arrow leading comment
                    => /* multi
                line */ string.Empty;↑
            }
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>() where T : class
                    // Arrow leading comment
                    /* multi
                        line */
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_and_expression_with_leading_multiline_comment_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T>()
                    where T : class
                    // Arrow leading comment
                    => /* multi
                line */ string.Empty;↑
            }
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>()
                    where T : class
                    // Arrow leading comment
                    /* multi
                        line */
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_and_expression_with_leading_multiline_comment_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T, T1>() where T : class where T1 : class
                    // Arrow leading comment
                    => /* multi
                line */ string.Empty;↑
            }
            """,
            """
            class C
            {
                private static string MethodUnderTest<T, T1>() where T : class where T1 : class
                    // Arrow leading comment
                    /* multi
                        line */
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_and_expression_with_leading_multiline_comment_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T, T1>()
                    where T : class
                    where T1 : class
                    // Arrow leading comment
                    => /* multi
                line */ string.Empty;↑
            }
            """,
            """
            class C
            {
                private static string MethodUnderTest<T, T1>()
                    where T : class
                    where T1 : class
                    // Arrow leading comment
                    /* multi
                        line */
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_and_expression_with_leading_multiline_comment_with_new_lines_trimming() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest()
                    // Arrow leading comment
                    => 
            
                    /* multi
                        line */ 
            
                    string.Empty;↑
            }
            """,
            """
            class C
            {
                private static string MethodUnderTest()
                    // Arrow leading comment
                    /* multi
                                line */
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_and_expression_with_leading_multiline_comment_with_new_lines_trimming_with_single_type_parameter_constraint_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T>() where T : class
                    // Arrow leading comment
                    => 
            
                    /* multi
                        line */ 
            
                    string.Empty;↑
            }
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>() where T : class
                    // Arrow leading comment
                    /* multi
                                line */
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_and_expression_with_leading_multiline_comment_with_new_lines_trimming_with_single_type_parameter_constraint_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T>()
                    where T : class
                    // Arrow leading comment
                    => 
            
                    /* multi
                        line */ 
            
                    string.Empty;↑
            }
            """,
            """
            class C
            {
                private static string MethodUnderTest<T>()
                    where T : class
                    // Arrow leading comment
                    /* multi
                                line */
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_and_expression_with_leading_multiline_comment_with_new_lines_trimming_with_two_type_parameter_constraints_on_same_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T, T1>() where T : class where T1 : class
                    // Arrow leading comment
                    => 
            
                    /* multi
                        line */ 
            
                    string.Empty;↑
            }
            """,
            """
            class C
            {
                private static string MethodUnderTest<T, T1>() where T : class where T1 : class
                    // Arrow leading comment
                    /* multi
                                line */
                    => string.Empty;
            }
            """
        );

    [Test]
    public Task Fix_when_leading_arrow_and_expression_with_leading_multiline_comment_with_new_lines_trimming_with_two_type_parameter_constraints_on_new_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static string MethodUnderTest<T, T1>()
                    where T : class
                    where T1 : class
                    // Arrow leading comment
                    => 
            
                    /* multi
                        line */ 
            
                    string.Empty;↑
            }
            """,
            """
            class C
            {
                private static string MethodUnderTest<T, T1>()
                    where T : class
                    where T1 : class
                    // Arrow leading comment
                    /* multi
                                line */
                    => string.Empty;
            }
            """
        );
}

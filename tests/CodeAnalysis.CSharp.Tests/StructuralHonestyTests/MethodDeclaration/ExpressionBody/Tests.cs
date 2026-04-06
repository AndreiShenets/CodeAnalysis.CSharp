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
}

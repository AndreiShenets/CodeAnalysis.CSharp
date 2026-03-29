using System;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests;

public partial class StructuralHonestyTests
{
    [Test]
    public Task No_diagnostic_for_canonical_multiline_equals_value_clause() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static readonly string Value =
                    GetValue(
                        1,
                        2
                    );

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """
        );

    [Test]
    public Task Reports_diagnostic_and_fixes_multiline_equals_value_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                private static readonly string Value ↓= GetValue(
                    1,
                    2)↑;

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """,
            """
            class C
            {
                private static readonly string Value =
                    GetValue(
                        1,
                        2
                    );

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_short_single_line_equals_value_clause() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static readonly string Value = GetValue();

                private static string GetValue() => string.Empty;
            }
            """
        );

    [Test]
    public Task Wraps_single_line_equals_value_clause_when_max_line_length_is_exceeded() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(80)
            .VerifyAsync(
                """
                class C
                {
                    private static readonly string Value ↓= GetValue(argumentOne, argumentTwo, argumentThree)↑;

                    private static string GetValue(string a, string b, string c) => a + b + c;

                    private const string argumentOne = "a";
                    private const string argumentTwo = "b";
                    private const string argumentThree = "c";
                }
                """,
                """
                class C
                {
                    private static readonly string Value =
                        GetValue(
                            argumentOne,
                            argumentTwo,
                            argumentThree
                        );

                    private static string GetValue(string a, string b, string c) => a + b + c;

                    private const string argumentOne = "a";
                    private const string argumentTwo = "b";
                    private const string argumentThree = "c";
                }
                """
            );

    [Test]
    public Task Uses_tab_indentation_for_equals_value_clause_when_configured() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(80)
            .WithIndentStyle("tab")
            .VerifyAsync(
                """
                class C
                {
                    private static readonly string Value ↓= GetValue(argumentOne, argumentTwo, argumentThree)↑;

                    private static string GetValue(string a, string b, string c) => a + b + c;

                    private const string argumentOne = "a";
                    private const string argumentTwo = "b";
                    private const string argumentThree = "c";
                }
                """,
                """
                class C
                {
                    private static readonly string Value =
                    	GetValue(
                    		argumentOne,
                    		argumentTwo,
                    		argumentThree
                    	);

                    private static string GetValue(string a, string b, string c) => a + b + c;

                    private const string argumentOne = "a";
                    private const string argumentTwo = "b";
                    private const string argumentThree = "c";
                }
                """
            );

    [Test]
    public Task Uses_custom_space_indentation_for_equals_value_clause_when_configured() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(80)
            .WithIndentSize(2)
            .VerifyAsync(
                """
                class C
                {
                    private static readonly string Value ↓= GetValue(argumentOne, argumentTwo, argumentThree)↑;

                    private static string GetValue(string a, string b, string c) => a + b + c;

                    private const string argumentOne = "a";
                    private const string argumentTwo = "b";
                    private const string argumentThree = "c";
                }
                """,
            """
            class C
            {
                private static readonly string Value =
                  GetValue(
                    argumentOne,
                    argumentTwo,
                    argumentThree
                  );

                private static string GetValue(string a, string b, string c) => a + b + c;

                private const string argumentOne = "a";
                private const string argumentTwo = "b";
                private const string argumentThree = "c";
            }
            """
            );

    [Test]
    public Task Reports_diagnostic_and_fixes_misindented_wrapped_equals_value_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                private static readonly string Value ↓=
                  GetValue(
                    1,
                    2)↑;

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """,
            """
            class C
            {
                private static readonly string Value =
                    GetValue(
                        1,
                        2
                    );

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """
        );

    [Test]
    public Task Preserves_comment_trivia_around_equals_value_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                private static readonly string Value ↓=
                /* keep */
                    GetValue(
                    1,
                    2)↑;

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """,
            """
            class C
            {
                private static readonly string Value =
                    /* keep */
                    GetValue(
                        1,
                        2
                    );

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """
        );

    [Test]
    public Task Preserves_complex_comment_trivia_around_equals_value_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                private static readonly string Value ↓=
                    /*comment1
                    comment2
                comment3*/ /*comment4
                comment5*/ GetValue(
                    1,
                    2)↑;

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """,
            """
            class C
            {
                private static readonly string Value =
                    /*comment1
                        comment2
                    comment3*/ /*comment4
                    comment5*/
                    GetValue(
                        1,
                        2
                    );

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """
        );

    [Test]
    public Task Canonical_equals_value_clause_fix_is_idempotent() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static readonly string Value =
                    GetValue(
                        1,
                        2
                    );

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """
        );

    [Test]
    public Task Fixes_nested_equals_value_clause_inside_nested_type() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
                """
                class C
                {
                    private sealed class Holder
                    {
                        public string Text ↓= GetValue(
                            1,
                            2)↑;

                        private static string GetValue(int a, int b) => $"{a}:{b}";
                    }
                }
                """,
                """
                class C
                {
                    private sealed class Holder
                    {
                        public string Text =
                            GetValue(
                                1,
                                2
                            );

                        private static string GetValue(int a, int b) => $"{a}:{b}";
                    }
                }
                """
            );

    [Test]
    public Task Leaves_leading_equals_layout_unchanged() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static readonly string Value
                    = GetValue(
                        1,
                        2);

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """
        );

    [Test]
    public Task Leaves_directive_adjacent_equals_value_clause_unchanged() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static readonly string Value =
            #if DEBUG
                    GetValue(
                        1,
                        2)
            #else
                    string.Empty
            #endif
                    ;

                private static string GetValue(int a, int b) => $"{a}:{b}";
            }
            """
        );

    [Test]
    public Task Uses_lf_line_endings_when_explicitly_configured()
        => VerifyConfiguredCodeFixAsync(
            """
            class C
            {
                private static readonly string Value ↓= GetValue(argumentOne, argumentTwo, argumentThree)↑;

                private static string GetValue(string a, string b, string c) => a + b + c;

                private const string argumentOne = "a";
                private const string argumentTwo = "b";
                private const string argumentThree = "c";
            }
            """.ReplaceLineEndings("\r\n"),
            "class C\r\n"
            + "{\r\n"
            + "    private static readonly string Value =\n"
            + "        GetValue(\n"
            + "            argumentOne,\n"
            + "            argumentTwo,\n"
            + "            argumentThree\n"
            + "        );\r\n"
            + "\r\n"
            + "    private static string GetValue(string a, string b, string c) => a + b + c;\r\n"
            + "\r\n"
            + "    private const string argumentOne = \"a\";\r\n"
            + "    private const string argumentTwo = \"b\";\r\n"
            + "    private const string argumentThree = \"c\";\r\n"
            + "}",
            static test => test
                .WithMaxLineLength(80)
                .WithEndOfLine("lf")
        );

    [Test]
    public Task Uses_crlf_line_endings_when_explicitly_configured()
        => VerifyConfiguredCodeFixAsync(
            """
            class C
            {
                private static readonly string Value ↓= GetValue(argumentOne, argumentTwo, argumentThree)↑;

                private static string GetValue(string a, string b, string c) => a + b + c;

                private const string argumentOne = "a";
                private const string argumentTwo = "b";
                private const string argumentThree = "c";
            }
            """.ReplaceLineEndings("\n"),
            "class C\n"
            + "{\n"
            + "    private static readonly string Value =\r\n"
            + "        GetValue(\r\n"
            + "            argumentOne,\r\n"
            + "            argumentTwo,\r\n"
            + "            argumentThree\r\n"
            + "        );\n"
            + "\n"
            + "    private static string GetValue(string a, string b, string c) => a + b + c;\n"
            + "\n"
            + "    private const string argumentOne = \"a\";\n"
            + "    private const string argumentTwo = \"b\";\n"
            + "    private const string argumentThree = \"c\";\n"
            + "}",
            static test => test
                .WithMaxLineLength(50)
                .WithEndOfLine("crlf")
        );

    private static Task VerifyConfiguredCodeFixAsync(
        string code,
        string fixedCode,
        Func<CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier>, CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier>> configure
    )
    {
        ParsedDiagnosticMarkup markup = DiagnosticMarkupParser.Parse(code);
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test = configure(
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
        );

        test.TestCode = markup.Source;
        test.FixedCode = fixedCode;

        DiagnosticResult diagnostic = new DiagnosticResult(new StructuralHonestyAnalyzer().SupportedDiagnostics[0]);

        foreach (ExpectedDiagnosticMarker expectedDiagnostic in markup.Diagnostics)
        {
            test.ExpectedDiagnostics.Add(diagnostic.WithSpan(expectedDiagnostic.LineSpan));
        }

        return test.RunAsync();
    }

    [Test]
    public async Task Preserves_inferred_line_endings_when_end_of_line_is_not_configured()
    {
        await T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
                class C
                {
                    private static readonly string Value ↓= GetValue(
                        1,
                        2)↑;

                    private static string GetValue(int a, int b) => $"{a}:{b}";
                }
                """.ReplaceLineEndings("\r\n"),
            """
                class C
                {
                    private static readonly string Value =
                        GetValue(
                            1,
                            2
                        );

                    private static string GetValue(int a, int b) => $"{a}:{b}";
                }
                """.ReplaceLineEndings("\r\n")
        );
        await T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
                class C
                {
                    private static readonly string Value ↓= GetValue(
                        1,
                        2)↑;

                    private static string GetValue(int a, int b) => $"{a}:{b}";
                }
                """.ReplaceLineEndings("\r"),
            """
                class C
                {
                    private static readonly string Value =
                        GetValue(
                            1,
                            2
                        );

                    private static string GetValue(int a, int b) => $"{a}:{b}";
                }
                """.ReplaceLineEndings("\r")
        );
        await T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
                class C
                {
                    private static readonly string Value ↓= GetValue(
                        1,
                        2)↑;

                    private static string GetValue(int a, int b) => $"{a}:{b}";
                }
                """.ReplaceLineEndings("\n"),
            """
                class C
                {
                    private static readonly string Value =
                        GetValue(
                            1,
                            2
                        );

                    private static string GetValue(int a, int b) => $"{a}:{b}";
                }
                """.ReplaceLineEndings("\n")
        );
    }
}

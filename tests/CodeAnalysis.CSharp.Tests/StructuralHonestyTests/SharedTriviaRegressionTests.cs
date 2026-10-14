using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests;

public sealed class SharedTriviaRegressionTests
{
    [Test]
    public Task Fix_inline_method_body_in_nested_class_preserves_declaration_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class Outer
                {
                    class Inner { ↓ASCA0001↓void M() ↓{ return; }↑↑ }
                }
                """,
                """
                class Outer
                {
                    class Inner { void M()
                    {
                        return;
                    } }
                }
                """
            );

    [Test]
    public Task Fix_preserves_directives_at_header_component_boundary_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "class C\n{\n    ↓public\n\n \t#if FIRST \r\n\nstatic\n\n  #else  \r\n disabled\r\n\n #endif  \n\nvoid M()\n{ }↑\n}",
                "class C\n{\n    public\n \t#if FIRST \r\n        static\n  #else  \r\n disabled\r\n\n #endif  \n        void M()\n    { }\n}"
            );

    [Test]
    public Task Fix_preserves_directives_at_header_component_boundary_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols()
            .VerifyAsync(
                "class C\n{\n    ↓public\n\n \t#if FIRST \r\n disabled\r\n\n  #else  \r\n\nstatic\n\n #endif  \n\nvoid M()\n{ }↑\n}",
                "class C\n{\n    public\n \t#if FIRST \r\n disabled\r\n\n  #else  \r\n        static\n #endif  \n        void M()\n    { }\n}"
            );

    [Test]
    public Task Fix_block_boundaries_preserves_directives_and_disabled_text_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "class C\n{\n    ↓ASCA0001↓void M()\n    ↓{\n\n \t#if FIRST  \r\n\nreturn;\n\n  #else \r disabled\r\n\n #endif \n\n}↑↑\n}",
                "class C\n{\n    void M()\r\n    {\r\n \t#if FIRST  \r\n\r\n        return;\r\n\r\n  #else \r disabled\r\n\n #endif \n    }\n}"
            );

    [Test]
    public Task Fix_block_boundaries_preserves_directives_and_disabled_text_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .WithPreprocessorSymbols()
            .VerifyAsync(
                "class C\n{\n    ↓ASCA0001↓void M()\n    ↓{\n\n \t#if FIRST  \r\n disabled\r\n\n  #else \r\nreturn;\n\n #endif \n\n}↑↑\n}",
                "class C\n{\n    void M()\r\n    {\r\n \t#if FIRST  \r\n disabled\r\n\n  #else \r\n        return;\r\n\r\n #endif \n    }\n}"
            );

    [Test]
    public Task Fix_aligns_guarding_semicolon_comment_with_declaration_and_shifts_adjacent_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓string M()
                        => // expression
                            string.Empty

                            /* terminator
                  clamp */ /* adjacent
                              nested */ ;↑
                }
                """,
                """
                class C
                {
                    string M()
                        => // expression
                            string.Empty
                    /* terminator
                clamp */ /* adjacent
                      nested */
                    ;
                }
                """
            );

    [Test]
    public Task Fix_aligns_guarding_semicolon_comments_using_custom_tabs_and_remainder_spaces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                class C
                {
                	↓int M()
                		=> // expression
                			0
                 /* terminator
                	  nested
                  end */ ;↑
                }
                """,
                """
                class C
                {
                	int M()
                		=> // expression
                			0
                	/* terminator
                		 nested
                	 end */
                	;
                }
                """
            );

    [Test]
    public Task Fix_preserves_directive_prefixes_endings_and_disabled_text_at_body_boundary_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "class C\n{\n    ↓void M()\r\n\n \t#if FIRST  // choice\r\n \t\n // active\n\n  #else \r\n  disabled\r\n\n \t#endif  \r\n\n{ }↑\n}",
                "class C\n{\n    void M()\n \t#if FIRST  // choice\r\n    // active\n  #else \r\n  disabled\r\n\n \t#endif  \r\n    { }\n}"
            );

    [Test]
    public Task Fix_preserves_directive_indentation_before_method_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "class C\n{\n \t#region  Header  \r\n    ↓void M()\n{ }↑\n  #endregion \r\n}",
                "class C\n{\n \t#region  Header  \r\n    void M()\r\n    { }\n  #endregion \r\n}"
            );

    [Test]
    public Task Fix_preserves_mixed_directive_endings_at_body_boundary_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .WithPreprocessorSymbols()
            .VerifyAsync(
                "class C\n{\n    ↓void M()\n\n \t#if FIRST  // choice\r\n\n  disabled\r\n \t\n  #else \r\n\n // active\n\n \t#endif  \n\n{ }↑\n}",
                "class C\n{\n    void M()\r\n \t#if FIRST  // choice\r\n\n  disabled\r\n \t\n  #else \r\n    // active\r\n \t#endif  \n    { }\n}"
            );

    [Test]
    public Task Fix_preserves_directives_and_disabled_text_between_arrow_and_expression_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "class C\n{\n    ↓ASCA0001↓int M() ↓=>\n\n  #if FIRST \n\n0↑\n\n \t#else  // other\r\n disabled\r\n\n #endif \r\n;↑\n}",
                "class C\n{\n    int M() =>\r  #if FIRST \n        0\r \t#else  // other\r\n disabled\r\n\n #endif \r\n    ;\n}"
            );

    [Test]
    public Task Fix_preserves_directives_and_disabled_text_between_arrow_and_expression_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .WithPreprocessorSymbols()
            .VerifyAsync(
                "class C\n{\n    ↓ASCA0001↓int M() ↓=>\n\n  #if FIRST \n disabled\n\n \t#else  // other\r\n\n0↑\n\n #endif \r\n;↑\n}",
                "class C\n{\n    int M() =>\r  #if FIRST \n disabled\n\n \t#else  // other\r\n        0\r #endif \r\n    ;\n}"
            );

    [Test]
    public Task No_diagnostic_for_directive_prefixes_and_endings_conflicting_with_configuration_with_symbol() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "class C\n{\n    void M()\n \t#if FIRST  // choice\r\n    // active\n  #else \r\n  disabled\r\n\n \t#endif  \r\n    { }\n}"
            );

    [Test]
    public Task No_diagnostic_for_mixed_directive_endings_conflicting_with_configuration_without_symbol() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("crlf")
            .WithPreprocessorSymbols()
            .VerifyAsync(
                "class C\n{\n    void M()\r\n \t#if FIRST  // choice\r\n\n  disabled\r\n \t\n  #else \r\n    // active\r\n \t#endif  \n    { }\n}"
            );

    [Test]
    public Task No_diagnostic_for_guarding_semicolon_comment_at_declaration_baseline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                string M()
                    => // expression
                        string.Empty
                /* terminator
            clamp */ /* adjacent
                  nested */
                ;
            }
            """
        );
}

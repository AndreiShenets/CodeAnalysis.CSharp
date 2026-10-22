using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests;

[Skip("All current test classes are temporarily skipped.")]
public sealed class SharedTriviaRegressionTests
{
    [Test]
    public Task Fix_separates_method_semicolon_below_mixed_adjacent_trailing_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    int M() => 1 /* first */ /* multiline
                 keep */  /* adjacent
                  keep too */ /* last */ ;
                }↑
                """,
                """
                class C
                {
                    int M() =>
                        1 /* first */ /* multiline
                 keep */  /* adjacent
                  keep too */ /* last */
                    ;
                }
                """
            );

    [Test]
    public Task Fix_trims_semicolon_gaps_and_aligns_standalone_comments_after_trailing_comment_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    int M() =>
                        1 /* attached
                 keep */ // value

                	
                            /* terminator
                              detail */ /* adjacent */


                            ; /* trailing
                 keep too */
                }↑
                """,
                """
                class C
                {
                    int M() =>
                        1 /* attached
                 keep */ // value
                    /* terminator
                      detail */ /* adjacent */
                    ; /* trailing
                 keep too */
                }
                """
            );

    [Test]
    public Task Fix_separates_method_semicolon_using_tabs_without_shifting_attached_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓class C
                {
                	int M()
                		=> 1 /* attached
                 keep	interior */;
                }↑
                """,
                """
                class C
                {
                	int M()
                		=> 1 /* attached
                 keep	interior */
                	;
                }
                """
            );

    [Test]
    public Task Fix_preserves_semicolon_boundary_directives_and_disabled_text_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                ↓class C
                {
                    int M() =>
                        1 /* attached
                 keep */

                 #if FIRST // choice

                            /* terminator
                              detail */ ;
                  #else
                  ; /* disabled

                   keep */
                 #endif
                }↑
                """,
                """
                class C
                {
                    int M() =>
                        1 /* attached
                 keep */
                 #if FIRST // choice
                    /* terminator
                      detail */
                    ;
                  #else
                  ; /* disabled

                   keep */
                 #endif
                }
                """
            );

    [Test]
    public Task Fix_preserves_semicolon_boundary_directives_and_disabled_text_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓class C
                {
                    int M() =>
                        1 /* attached
                 keep */

                 #if FIRST // choice

                            /* terminator
                              detail */ ;
                  #else
                  ; /* disabled

                   keep */
                 #endif
                }↑
                """,
                """
                class C
                {
                    int M() =>
                        1 /* attached
                 keep */
                 #if FIRST // choice

                            /* terminator
                              detail */ ;
                  #else
                    ; /* disabled

                   keep */
                 #endif
                }
                """
            );

    [Test]
    public Task Fix_infers_crlf_when_separating_method_semicolon_preserving_mixed_comment_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓class C\r\n{\r\n    int M() => 1 /* attached\n keep\r\n\tinterior */;\r\n}↑",
                "class C\r\n{\r\n    int M() =>\r\n        1 /* attached\n keep\r\n\tinterior */\r\n    ;\r\n}"
            );

    [Test]
    public Task Fix_uses_configured_lf_for_method_semicolon_preserving_comment_crlf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C\n{\n    int M() => 1 /* attached\r\n keep */;\n}↑",
                "class C\n{\n    int M() =>\n        1 /* attached\r\n keep */\n    ;\n}"
            );

    [Test]
    public Task Fix_uses_configured_crlf_for_method_semicolon_preserving_comment_cr() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓class C\n{\n    int M() => 1 /* attached\r keep */;\n}↑",
                "class C\n{\n    int M() =>\r\n        1 /* attached\r keep */\r\n    ;\n}"
            );

    [Test]
    public Task Fix_uses_configured_cr_for_method_semicolon_preserving_comment_lf_and_directive_crlf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓class C\n{\n    int M() => 1 /* attached\n keep */\n\n \t#pragma warning disable CS0618 \r\n\n        ;\n}↑",
                "class C\n{\n    int M() =>\r        1 /* attached\n keep */\r \t#pragma warning disable CS0618 \r\n    ;\n}"
            );

    [Test]
    public Task No_diagnostic_for_constructor_attached_semicolon_after_multiline_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                extern C() /* attached
             unchanged */;
            }
            """
        );

    [Test]
    public Task Fix_method_semicolon_does_not_change_sibling_constructor_attached_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    extern C() /* constructor
                 unchanged */;

                    int M() => 1 /* method
                 unchanged */;
                }↑
                """,
                """
                class C
                {
                    extern C() /* constructor
                 unchanged */;

                    int M() =>
                        1 /* method
                 unchanged */
                    ;
                }
                """
            );

    [Test]
    public Task Fix_inline_method_body_in_nested_class_preserves_declaration_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class Outer
                {
                    class Inner { void M() { return; } }
                }↑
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
                "↓class C\n{\n    public\n\n \t#if FIRST \r\n\nstatic\n\n  #else  \r\n disabled\r\n\n #endif  \n\nvoid M()\n{ }\n}↑",
                "class C\n{\n    public\n \t#if FIRST \r\n        static\n  #else  \r\n disabled\r\n\n #endif  \n        void M()\n    { }\n}"
            );

    [Test]
    public Task Fix_preserves_directives_at_header_component_boundary_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols()
            .VerifyAsync(
                "↓class C\n{\n    public\n\n \t#if FIRST \r\n disabled\r\n\n  #else  \r\n\nstatic\n\n #endif  \n\nvoid M()\n{ }\n}↑",
                "class C\n{\n    public\n \t#if FIRST \r\n disabled\r\n\n  #else  \r\n        static\n #endif  \n        void M()\n    { }\n}"
            );

    [Test]
    public Task Fix_block_boundaries_preserves_directives_and_disabled_text_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "↓class C\n{\n    void M()\n    {\n\n \t#if FIRST  \r\n\nreturn;\n\n  #else \r disabled\r\n\n #endif \n\n}\n}↑",
                "class C\n{\n    void M()\r\n    {\r\n \t#if FIRST  \r\n\r\n        return;\r\n\r\n  #else \r disabled\r\n\n #endif \n    }\n}"
            );

    [Test]
    public Task Fix_block_boundaries_preserves_directives_and_disabled_text_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .WithPreprocessorSymbols()
            .VerifyAsync(
                "↓class C\n{\n    void M()\n    {\n\n \t#if FIRST  \r\n disabled\r\n\n  #else \r\nreturn;\n\n #endif \n\n}\n}↑",
                "class C\n{\n    void M()\r\n    {\r\n \t#if FIRST  \r\n disabled\r\n\n  #else \r\n        return;\r\n\r\n #endif \n    }\n}"
            );

    [Test]
    public Task Fix_aligns_guarding_semicolon_comment_with_declaration_and_shifts_adjacent_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    string M()
                        => // expression
                            string.Empty

                            /* terminator
                  clamp */ /* adjacent
                              nested */ ;
                }↑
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
                ↓class C
                {
                	int M()
                		=> // expression
                			0
                 /* terminator
                	  nested
                  end */ ;
                }↑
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
                "↓class C\n{\n    void M()\r\n\n \t#if FIRST  // choice\r\n \t\n // active\n\n  #else \r\n  disabled\r\n\n \t#endif  \r\n\n{ }\n}↑",
                "class C\n{\n    void M()\n \t#if FIRST  // choice\r\n    // active\n  #else \r\n  disabled\r\n\n \t#endif  \r\n    { }\n}"
            );

    [Test]
    public Task Fix_preserves_directive_indentation_before_method_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓class C\n{\n \t#region  Header  \r\n    void M()\n{ }\n  #endregion \r\n}↑",
                "class C\n{\n \t#region  Header  \r\n    void M()\r\n    { }\n  #endregion \r\n}"
            );

    [Test]
    public Task Fix_preserves_mixed_directive_endings_at_body_boundary_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .WithPreprocessorSymbols()
            .VerifyAsync(
                "↓class C\n{\n    void M()\n\n \t#if FIRST  // choice\r\n\n  disabled\r\n \t\n  #else \r\n\n // active\n\n \t#endif  \n\n{ }\n}↑",
                "class C\n{\n    void M()\r\n \t#if FIRST  // choice\r\n\n  disabled\r\n \t\n  #else \r\n    // active\r\n \t#endif  \n    { }\n}"
            );

    [Test]
    public Task Fix_preserves_directives_and_disabled_text_between_arrow_and_expression_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "↓class C\n{\n    int M() =>\n\n  #if FIRST \n\n0\n\n \t#else  // other\r\n disabled\r\n\n #endif \r\n;\n}↑",
                "class C\n{\n    int M() =>\r  #if FIRST \n        0\r \t#else  // other\r\n disabled\r\n\n #endif \r\n    ;\n}"
            );

    [Test]
    public Task Fix_preserves_directives_and_disabled_text_between_arrow_and_expression_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .WithPreprocessorSymbols()
            .VerifyAsync(
                "↓class C\n{\n    int M() =>\n\n  #if FIRST \n disabled\n\n \t#else  // other\r\n\n0\n\n #endif \r\n;\n}↑",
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

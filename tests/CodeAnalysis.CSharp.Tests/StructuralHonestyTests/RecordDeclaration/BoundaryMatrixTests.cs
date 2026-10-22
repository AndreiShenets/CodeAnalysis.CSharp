using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RecordDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class BoundaryMatrixTests
{
    [Test]
    public Task Fix_section_preserves_opaque_multiline_constraint_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record R<T, U> where T : System.Collections.Generic.IEnumerable<
                  int

                 > where U : class;↑
                """,
                """
                record R<T, U>
                    where T
                        : System.Collections.Generic.IEnumerable<
                  int

                 >
                    where U : class;
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_comments_at_both_section_boundaries() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            record R<T, U>  /* header */ where T : class /* sibling */  where U : class;
            """
        );

    [Test]
    public Task No_diagnostic_for_standalone_comment_interiors_at_correct_baseline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            record R<T, U>
                /* first
             interior */
                where T : class
                /* second
            interior */
                where U : class;
            """
        );

    [Test]
    public Task Fix_standalone_comment_sequences_at_both_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record R<T, U>
                /* first
                  detail

                 end */ where T : class
                /* second */ /* adjacent
                 detail */ where U : class // final

                  ;↑
                """,
                """
                record R<T, U>
                    /* first
                      detail

                     end */
                    where T : class
                    /* second */ /* adjacent
                     detail */
                    where U : class // final

                  ;
                """
            );

    [Test]
    public Task Fix_deindented_section_comments_saturate_at_column_zero() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record class R<T, U>
                        /* first
                 x
                            detail */ where T : class
                        /* second
                x
                          detail */ where U : class;↑
                """,
                """
                record class R<T, U>
                    /* first
                x
                        detail */
                    where T : class
                    /* second
                x
                      detail */
                    where U : class;
                """
            );

    [Test]
    public Task Fix_tab_comment_prefixes_preserve_visual_equality_and_render_remainders() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓record R<T, U>
                   /* first
                 untouched */ where T : class
                /* second
                 	detail	keep */ where U : class;↑
                """,
                """
                record R<T, U>
                	/* first
                 untouched */
                	where T : class
                	/* second
                		 detail	keep */
                	where U : class;
                """
            );

    [Test]
    public Task Fix_section_comment_indentation_preserves_mixed_internal_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓record R<T, U>\r\n/* first\r\n x\r y */ where T : class\r\n/* second\r x\r\n y */ where U : class;↑",
                "record R<T, U>\n    /* first\r\n     x\r     y */\n    where T : class\n    /* second\r     x\r\n     y */\n    where U : class;"
            );

    [Test]
    public Task Fix_directives_at_both_section_boundaries_with_symbols_defined() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST", "SECOND")
            .VerifyAsync(
                """
                ↓record R<T, U>

                #if FIRST

                where T : class
                #else
                  where T : struct
                #endif

                #if SECOND

                where U : class
                #else
                      where U : struct
                #endif
                  ;↑
                """,
                """
                record R<T, U>
                #if FIRST
                    where T : class
                #else
                  where T : struct
                #endif
                #if SECOND
                    where U : class
                #else
                      where U : struct
                #endif
                  ;
                """
            );

    [Test]
    public Task Fix_directives_at_both_section_boundaries_with_symbols_undefined() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record R<T, U>

                #if FIRST

                where T : class
                #else
                  where T : struct
                #endif

                #if SECOND

                where U : class
                #else
                      where U : struct
                #endif
                  ;↑
                """,
                """
                record R<T, U>
                #if FIRST

                where T : class
                #else
                    where T : struct
                #endif
                #if SECOND

                where U : class
                #else
                    where U : struct
                #endif
                  ;
                """
            );

    [Test]
    public Task Fix_structural_gaps_at_both_boundaries_preserves_final_exterior_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record R<T, U>

                where T : class

                where U : class

                  ;

                record class S<T, U>

                  	

                where T : class

                  	

                where U : class

                  { }↑
                """,
                """
                record R<T, U>
                    where T : class
                    where U : class

                  ;

                record class S<T, U>
                    where T : class
                    where U : class

                  { }
                """
            );

    [Test]
    public Task Fix_configured_crlf_at_both_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓record R<T, U>\nwhere T : class\nwhere U : class;↑",
                "record R<T, U>\r\n    where T : class\r\n    where U : class;"
            );

    [Test]
    public Task Fix_configured_lf_at_both_section_boundaries_preserves_directive_cr() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓record R<T, U>\r\n  #if true  \rwhere T : class\r\n  #endif  \rwhere U : class;↑",
                "record R<T, U>\n  #if true  \r    where T : class\n  #endif  \r    where U : class;"
            );

    [Test]
    public Task Fix_configured_cr_at_both_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓record R<T, U>\nwhere T : class\nwhere U : class;↑",
                "record R<T, U>\r    where T : class\r    where U : class;"
            );

    [Test]
    public Task Fix_inferred_cr_introduces_matching_sibling_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓record R<T, U>\rwhere T : class where U : class;↑",
                "record R<T, U>\r    where T : class\r    where U : class;"
            );

    [Test]
    public Task Fix_inferred_lf_introduces_matching_sibling_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓record R<T, U>\nwhere T : class where U : class;↑",
                "record R<T, U>\n    where T : class\n    where U : class;"
            );

    [Test]
    public Task Fix_invalid_eol_setting_infers_crlf_for_sibling_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "↓record R<T, U>\r\nwhere T : class where U : class;↑",
                "record R<T, U>\r\n    where T : class\r\n    where U : class;"
            );
}

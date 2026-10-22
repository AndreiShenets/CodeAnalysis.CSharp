using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RecordStructDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class TriviaTests
{
    [Test]
    public Task No_diagnostic_for_inline_block_comments_at_both_section_boundaries() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            record struct R<T, U> /* header */ where T : class /* sibling */ where U : class;
            """
        );

    [Test]
    public Task Fix_ordinary_breaks_at_both_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U>
                where T : class
                        where U : class;↑
                """,
                """
                record struct R<T, U>
                    where T : class
                    where U : class;
                """
            );

    [Test]
    public Task Fix_one_blank_line_at_both_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U>

                    where T : class

                    where U : class;↑
                """,
                """
                record struct R<T, U>
                    where T : class
                    where U : class;
                """
            );

    [Test]
    public Task Fix_multiple_blank_lines_at_both_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U>


                    where T : class


                    where U : class;↑
                """,
                """
                record struct R<T, U>
                    where T : class
                    where U : class;
                """
            );

    [Test]
    public Task Fix_whitespace_only_lines_at_both_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U>
                  	
                    where T : class
                	 	
                    where U : class;↑
                """,
                """
                record struct R<T, U>
                    where T : class
                    where U : class;
                """
            );

    [Test]
    public Task Fix_trailing_line_comments_at_both_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U>  // header

                where T : class  // first clause

                where U : class; // exterior↑
                """,
                """
                record struct R<T, U>  // header
                    where T : class  // first clause
                    where U : class; // exterior
                """
            );

    [Test]
    public Task Fix_trailing_multiline_comment_groups_keep_interiors_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U> /* header
                 exact */ /* next */ where T : class /* sibling
                  exact */ /* last */ where U : class;↑
                """,
                """
                record struct R<T, U> /* header
                 exact */ /* next */
                    where T : class /* sibling
                  exact */ /* last */
                    where U : class;
                """
            );

    [Test]
    public Task Fix_standalone_comment_groups_shift_visual_indentation_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U>

                /* first */ /* header
                  text

                end */ /* adjacent
                 detail */ where T : class

                // sibling
                 /* separate
                   text */ where U : class;↑
                """,
                """
                record struct R<T, U>
                    /* first */ /* header
                      text

                    end */ /* adjacent
                     detail */
                    where T : class
                    // sibling
                    /* separate
                      text */
                    where U : class;
                """
            );

    [Test]
    public Task Fix_standalone_comment_negative_deltas_saturate_at_zero_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U>
                        /* header
                  shallow
                         deep */ where T : class
                            /* sibling
                   shallow
                             deep */ where U : class;↑
                """,
                """
                record struct R<T, U>
                    /* header
                shallow
                     deep */
                    where T : class
                    /* sibling
                shallow
                     deep */
                    where U : class;
                """
            );

    [Test]
    public Task Fix_standalone_comments_keep_mixed_internal_eols_and_blank_lines_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓record struct R<T, U>\r\n/* header\r text\n \t\r\n end */ where T : class\r\n/* sibling\n text\tcontent\r\n\r end */ where U : class;↑",
                "record struct R<T, U>\n    /* header\r     text\n \t\r\n     end */\n    where T : class\n    /* sibling\n     text\tcontent\r\n\r     end */\n    where U : class;"
            );

    [Test]
    public Task Fix_directives_keep_exact_whitespace_and_mixed_terminators_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓record struct R<T, U>\r\n\r\n \t#region Section  \r\r\nwhere T : class\r\n\r\n  #pragma warning disable CS0618  \n\r\n \t#endregion  \r\n\r\nwhere U : class;↑",
                "record struct R<T, U>\n \t#region Section  \r    where T : class\n  #pragma warning disable CS0618  \n \t#endregion  \r\n    where U : class;"
            );

    [Test]
    public Task Fix_conditional_section_boundaries_with_symbol_preserve_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                ↓record struct R<T, U>
                #if FIRST

                where T : class

                #else
                  where T : struct  /* alternate */

                #endif
                #if FIRST

                where U : class
                #else
                   where U : struct  /* alternate */
                #endif
                  ;↑
                """,
                """
                record struct R<T, U>
                #if FIRST
                    where T : class
                #else
                  where T : struct  /* alternate */

                #endif
                #if FIRST
                    where U : class
                #else
                   where U : struct  /* alternate */
                #endif
                  ;
                """
            );

    [Test]
    public Task Fix_conditional_section_boundaries_without_symbol_preserve_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓record struct R<T, U>
                #if FIRST

                where T : class

                #else
                  where T : struct  /* alternate */

                #endif
                #if FIRST

                where U : class
                #else
                   where U : struct  /* alternate */
                #endif
                  ;↑
                """,
                """
                record struct R<T, U>
                #if FIRST

                where T : class

                #else
                    where T : struct  /* alternate */
                #endif
                #if FIRST

                where U : class
                #else
                    where U : struct  /* alternate */
                #endif
                  ;
                """
            );

    [Test]
    public Task Fix_section_preserves_final_clause_comments_and_semicolon_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U>
                where T : class
                where U : class  // final clause

                 /* exterior
                exact */

                  ; // declaration

                record struct Following;↑
                """,
                """
                record struct R<T, U>
                    where T : class
                    where U : class  // final clause

                 /* exterior
                exact */

                  ; // declaration

                record struct Following;
                """
            );

    [Test]
    public Task Fix_section_preserves_final_clause_comments_and_body_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U>
                where T : class
                where U : class /* exterior
                 exact */ /* next */


                  // body guard

                  { }↑
                """,
                """
                record struct R<T, U>
                    where T : class
                    where U : class /* exterior
                 exact */ /* next */


                  // body guard

                  { }
                """
            );
}

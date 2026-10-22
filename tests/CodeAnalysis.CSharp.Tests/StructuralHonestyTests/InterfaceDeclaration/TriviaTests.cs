using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.InterfaceDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class TriviaTests
{
    [Test]
    public Task Fix_one_blank_line_at_header_and_sibling_starts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T, U>

                    where T : class

                    where U : class
                { }↑
                """,
                """
                interface I<T, U>
                    where T : class
                    where U : class
                { }
                """
            );

    [Test]
    public Task Fix_multiple_blank_lines_at_header_and_sibling_starts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T, U>


                    where T : class


                    where U : class
                { }↑
                """,
                """
                interface I<T, U>
                    where T : class
                    where U : class
                { }
                """
            );

    [Test]
    public Task Fix_whitespace_only_lines_at_header_and_sibling_starts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T, U>
                  	
                    where T : class
                	 
                    where U : class
                { }↑
                """,
                """
                interface I<T, U>
                    where T : class
                    where U : class
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_block_comments_at_both_section_boundaries() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I<T, U> /* header */ where T : class /* sibling */ where U : class { }
            """
        );

    [Test]
    public Task Fix_line_comments_stay_with_header_and_preceding_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T, U>  // header

                where T : class  // sibling

                where U : class // exterior
                { }↑
                """,
                """
                interface I<T, U>  // header
                    where T : class  // sibling
                    where U : class // exterior
                { }
                """
            );

    [Test]
    public Task Fix_trailing_block_comments_stay_with_preceding_code_when_section_expands() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T, U> /* header */ where T : class /* sibling */
                where U : class { }↑
                """,
                """
                interface I<T, U> /* header */
                    where T : class /* sibling */
                    where U : class { }
                """
            );

    [Test]
    public Task Fix_trailing_multiline_comment_sequences_keep_interiors_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T, U> /* header
                 exact */ /* next */ where T : class /* sibling
                  exact */ /* last */ where U : class { }↑
                """,
                """
                interface I<T, U> /* header
                 exact */ /* next */
                    where T : class /* sibling
                  exact */ /* last */
                    where U : class { }
                """
            );

    [Test]
    public Task Fix_mixed_trailing_and_standalone_comment_ownership_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T, U> /* header */ // trailing

                /* first */ /* explanation
                  text

                end */ where T : class /* sibling */ // trailing

                // second
                /* explanation
                 text */ where U : class
                { }↑
                """,
                """
                interface I<T, U> /* header */ // trailing
                    /* first */ /* explanation
                      text

                    end */
                    where T : class /* sibling */ // trailing
                    // second
                    /* explanation
                     text */
                    where U : class
                { }
                """
            );

    [Test]
    public Task Fix_standalone_comment_negative_delta_saturates_at_zero_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T, U>
                        /* header
                  shallow
                         deep */ where T : class
                        /* sibling
                 shallow
                         deep */ where U : class
                { }↑
                """,
                """
                interface I<T, U>
                    /* header
                shallow
                     deep */
                    where T : class
                    /* sibling
                shallow
                     deep */
                    where U : class
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_aligned_standalone_comments_with_irregular_interiors() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I<T, U>
                /* header
             irregular
            	text */
                where T : class
                /* sibling
            exact */
                where U : class
            { }
            """
        );

    [Test]
    public Task Fix_directives_at_both_boundaries_keep_exact_text_and_remove_adjacent_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T, U>

                 #region Header  

                where T : class

                  #pragma warning disable CS0618  

                where U : class
                 #endregion  
                { }↑
                """,
                """
                interface I<T, U>
                 #region Header  
                    where T : class
                  #pragma warning disable CS0618  
                    where U : class
                 #endregion  
                { }
                """
            );

    [Test]
    public Task Fix_conditional_sections_with_symbol_preserve_disabled_text_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                ↓interface I<T, U>
                 #if FIRST  

                where T : class

                 #else  
                  where T : struct /* alternate */

                 #endif  

                 #if FIRST  

                where U : class

                 #else  
                  where U : struct /* alternate */

                 #endif  
                { }↑
                """,
                """
                interface I<T, U>
                 #if FIRST  
                    where T : class
                 #else  
                  where T : struct /* alternate */

                 #endif  
                 #if FIRST  
                    where U : class

                 #else  
                  where U : struct /* alternate */

                 #endif  
                { }
                """
            );

    [Test]
    public Task Fix_conditional_sections_without_symbol_preserve_disabled_text_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓interface I<T, U>
                 #if FIRST  

                where T : class

                 #else  
                  where T : struct /* alternate */

                 #endif  

                 #if FIRST  

                where U : class

                 #else  
                  where U : struct /* alternate */

                 #endif  
                { }↑
                """,
                """
                interface I<T, U>
                 #if FIRST  

                where T : class

                 #else  
                    where T : struct /* alternate */
                 #endif  
                 #if FIRST  

                where U : class

                 #else  
                    where U : struct /* alternate */

                 #endif  
                { }
                """
            );

    [Test]
    public Task Fix_section_starts_preserves_leading_trivia_and_final_clause_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                /// <summary>Keep documentation.</summary>
                ↓[System.Obsolete]
                interface I<T, U>
                where T : class
                where U : class /* exterior
                 exact */

                  // body exterior

                { }

                interface Following { }↑
                """,
                """
                /// <summary>Keep documentation.</summary>
                [System.Obsolete]
                interface I<T, U>
                    where T : class
                    where U : class /* exterior
                 exact */

                  // body exterior

                { }

                interface Following { }
                """
            );

    [Test]
    public Task No_diagnostic_for_final_clause_exterior_gaps_and_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I<T, U>
                where T : class
                where U : class

            	 
              /* exterior
            exact */

            { }
            """
        );
}

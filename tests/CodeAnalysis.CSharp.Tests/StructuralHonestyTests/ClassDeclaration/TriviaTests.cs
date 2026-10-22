using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ClassDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class TriviaTests
{
    [Test]
    public Task No_diagnostic_for_inline_single_line_comments_at_both_section_boundaries() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<T, U> /* header */ where T : class /* sibling */ where U : class { }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_section_comments() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<T, U> // header
                // first clause
                where T : class // constraint
                /* sibling
             irregular interior */
                where U : class
            { }
            """
        );

    [Test]
    public Task Fix_one_blank_line_at_both_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>

                where T : class

                where U : class
                { }↑
                """,
                """
                class C<T, U>
                    where T : class
                    where U : class
                { }
                """
            );

    [Test]
    public Task Fix_multiple_blank_lines_at_both_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>


                where T : class


                where U : class
                { }↑
                """,
                """
                class C<T, U>
                    where T : class
                    where U : class
                { }
                """
            );

    [Test]
    public Task Fix_whitespace_only_lines_at_both_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>
                  	
                where T : class
                  	
                where U : class
                { }↑
                """,
                """
                class C<T, U>
                    where T : class
                    where U : class
                { }
                """
            );

    [Test]
    public Task Fix_trailing_line_comments_stay_with_header_and_preceding_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>  // header

                where T : class  // first clause

                where U : class
                { }↑
                """,
                """
                class C<T, U>  // header
                    where T : class  // first clause
                    where U : class
                { }
                """
            );

    [Test]
    public Task Fix_count_expansion_preserves_trailing_single_line_block_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U, V> /* header */ where T : class /* first */ where U : class /* second */ where V : class { }↑
                """,
                """
                class C<T, U, V> /* header */
                    where T : class /* first */
                    where U : class /* second */
                    where V : class { }
                """
            );

    [Test]
    public Task Fix_trailing_multiline_comments_separate_clause_starts_without_shifting_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U> /* header
                 exact */ where T : class /* sibling
                  exact */ where U : class
                { }↑
                """,
                """
                class C<T, U> /* header
                 exact */
                    where T : class /* sibling
                  exact */
                    where U : class
                { }
                """
            );

    [Test]
    public Task Fix_standalone_line_comments_follow_clause_baseline_and_remove_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>

                // first clause

                where T : class

                // sibling clause

                where U : class
                { }↑
                """,
                """
                class C<T, U>
                    // first clause
                    where T : class
                    // sibling clause
                    where U : class
                { }
                """
            );

    [Test]
    public Task Fix_standalone_block_comments_precede_clause_starts_on_separate_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>
                /* first */ where T : class
                /* sibling */ where U : class
                { }↑
                """,
                """
                class C<T, U>
                    /* first */
                    where T : class
                    /* sibling */
                    where U : class
                { }
                """
            );

    [Test]
    public Task Fix_mixed_standalone_comment_sequences_at_both_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>
                /* first */ /* detail
                  text

                end */ // last

                where T : class
                /* sibling
                 text */ /* final */ where U : class
                { }↑
                """,
                """
                class C<T, U>
                    /* first */ /* detail
                      text

                    end */ // last
                    where T : class
                    /* sibling
                     text */ /* final */
                    where U : class
                { }
                """
            );

    [Test]
    public Task Fix_sibling_comment_uses_section_baseline_after_constraint_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>
                    where T
                        : class,
                        new() // constructor
                /* sibling
                  explanation */ where U : class,
                new()
                { }↑
                """,
                """
                class C<T, U>
                    where T
                        : class,
                        new() // constructor
                    /* sibling
                      explanation */
                    where U
                        : class,
                        new()
                { }
                """
            );

    [Test]
    public Task Fix_directives_at_both_section_boundaries_preserve_exact_text_and_remove_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>

                 #region Constraints  

                where T : class

                  #pragma warning disable CS0618  

                #endregion  

                where U : class
                { }↑
                """,
                """
                class C<T, U>
                 #region Constraints  
                    where T : class
                  #pragma warning disable CS0618  
                #endregion  
                    where U : class
                { }
                """
            );

    [Test]
    public Task Fix_conditional_first_clause_with_symbol_preserves_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("REFERENCE")
            .VerifyAsync(
                """
                ↓class C<T, U>
                 #if REFERENCE  

                 where T : class /* reference */

                #else
                  where T : struct  /* value */

                #endif
                where U : class
                { }↑
                """,
                """
                class C<T, U>
                 #if REFERENCE  
                    where T : class /* reference */
                #else
                  where T : struct  /* value */

                #endif
                    where U : class
                { }
                """
            );

    [Test]
    public Task Fix_conditional_first_clause_without_symbol_preserves_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓class C<T, U>
                 #if REFERENCE  

                 where T : class /* reference */

                #else
                  where T : struct  /* value */

                #endif
                where U : class
                { }↑
                """,
                """
                class C<T, U>
                 #if REFERENCE  

                 where T : class /* reference */

                #else
                    where T : struct  /* value */
                #endif
                    where U : class
                { }
                """
            );

    [Test]
    public Task Fix_conditional_sibling_clause_with_symbol_preserves_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("REFERENCE")
            .VerifyAsync(
                """
                ↓class C<T, U> where T : class

                 #if REFERENCE  

                 where U : class /* reference */

                #else
                  where U : struct  /* value */

                #endif
                { }↑
                """,
                """
                class C<T, U>
                    where T : class
                 #if REFERENCE  
                    where U : class /* reference */

                #else
                  where U : struct  /* value */

                #endif
                { }
                """
            );

    [Test]
    public Task Fix_conditional_sibling_clause_without_symbol_preserves_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓class C<T, U> where T : class

                 #if REFERENCE  

                 where U : class /* reference */

                #else
                  where U : struct  /* value */

                #endif
                { }↑
                """,
                """
                class C<T, U>
                    where T : class
                 #if REFERENCE  

                 where U : class /* reference */

                #else
                    where U : struct  /* value */

                #endif
                { }
                """
            );

    [Test]
    public Task Fix_section_preserves_final_clause_exterior_comments_directives_and_body_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>
                where T : class
                where U : class /* exterior
                 exact */

                  // body boundary
                 #region Body  

                   { }
                #endregion


                class Following { }↑
                """,
                """
                class C<T, U>
                    where T : class
                    where U : class /* exterior
                 exact */

                  // body boundary
                 #region Body  

                   { }
                #endregion


                class Following { }
                """
            );

    [Test]
    public Task No_diagnostic_for_final_clause_exterior_multiline_comment_and_body_gap() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<T> where T : class /* exterior
             exact */

               // body boundary

              { }

            class Following { }
            """
        );
}

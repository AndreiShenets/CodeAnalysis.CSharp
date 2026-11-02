using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.DelegateDeclaration;

[Skip(
    "Legacy coverage pending reconciliation with reviewed Syntax/DelegateDeclaration tests under "
    + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/35; update superseded expectations before re-enabling."
)]
public class TriviaTests
{
    [Test]
    public Task No_diagnostic_for_aligned_authored_clause_breaks() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate void D<T, U>()
                where T : class
                where U : class;
            """
        );

    [Test]
    public Task Fix_ordinary_breaks_at_both_clause_start_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>()
                where T : class
                        where U : class;↑
                """,
                """
                delegate void D<T, U>()
                    where T : class
                    where U : class;
                """
            );

    [Test]
    public Task Fix_one_blank_line_at_both_clause_start_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>()

                    where T : class

                    where U : class;↑
                """,
                """
                delegate void D<T, U>()
                    where T : class
                    where U : class;
                """
            );

    [Test]
    public Task Fix_multiple_blank_lines_at_both_clause_start_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>()


                    where T : class


                    where U : class;↑
                """,
                """
                delegate void D<T, U>()
                    where T : class
                    where U : class;
                """
            );

    [Test]
    public Task Fix_whitespace_only_lines_at_both_clause_start_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>()
                  	
                where T : class
                	  
                where U : class;↑
                """,
                """
                delegate void D<T, U>()
                    where T : class
                    where U : class;
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_block_comments_at_both_boundaries() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate void D<T, U>()  /* header */ where T : class /* sibling */  where U : class;
            """
        );

    [Test]
    public Task Fix_line_comments_keep_attachment_and_remove_structural_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>()  // header

                where T : class  // first clause

                where U : class;↑
                """,
                """
                delegate void D<T, U>()  // header
                    where T : class  // first clause
                    where U : class;
                """
            );

    [Test]
    public Task Fix_inline_block_comments_stay_with_preceding_tokens_when_section_expands() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U, V>() /* header */ where T : class /* first */ where U : class /* second */ where V : class;↑
                """,
                """
                delegate void D<T, U, V>() /* header */
                    where T : class /* first */
                    where U : class /* second */
                    where V : class;
                """
            );

    [Test]
    public Task Fix_trailing_multiline_comments_preserve_interiors_and_separate_following_clauses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>() /* header
                 exact */ where T : class /* first
                  exact */ where U : class;↑
                """,
                """
                delegate void D<T, U>() /* header
                 exact */
                    where T : class /* first
                  exact */
                    where U : class;
                """
            );

    [Test]
    public Task Fix_standalone_line_comments_align_with_following_clauses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>()

                // first

                where T : class

                        // second

                where U : class;↑
                """,
                """
                delegate void D<T, U>()
                    // first
                    where T : class
                    // second
                    where U : class;
                """
            );

    [Test]
    public Task Fix_standalone_block_comments_separate_following_clauses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>()
                /* first */ where T : class
                /* second */ where U : class;↑
                """,
                """
                delegate void D<T, U>()
                    /* first */
                    where T : class
                    /* second */
                    where U : class;
                """
            );

    [Test]
    public Task Fix_comment_sequences_preserve_grouping_and_shift_standalone_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>() /* trailing
                 exact */ /* next */ // last

                /* first */ /* explanation
                  text

                end */ /* continued
                 end */ where T : class /* trailing
                  untouched */ /* next */

                /* sibling
                 detail */ where U : class;↑
                """,
                """
                delegate void D<T, U>() /* trailing
                 exact */ /* next */ // last
                    /* first */ /* explanation
                      text

                    end */ /* continued
                     end */
                    where T : class /* trailing
                  untouched */ /* next */
                    /* sibling
                     detail */
                    where U : class;
                """
            );

    [Test]
    public Task Fix_standalone_comment_negative_delta_saturates_at_zero() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>()
                        /* first
                  shallow
                         deep */
                where T : class
                        /* sibling
                 shallow
                          deep */
                where U : class;↑
                """,
                """
                delegate void D<T, U>()
                    /* first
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
    public Task No_diagnostic_for_aligned_comments_with_irregular_interiors() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate void D<T, U>()
                /* first
             irregular */
                where T : class
                /* sibling
            	text */
                where U : class;
            """
        );

    [Test]
    public Task Fix_directives_preserve_indentation_and_remove_adjacent_gaps_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>()

                 #region Constraints

                where T : class

                  #endregion

                 #pragma warning disable CS0618

                where U : class;
                #pragma warning restore CS0618↑
                """,
                """
                delegate void D<T, U>()
                 #region Constraints
                    where T : class
                  #endregion
                 #pragma warning disable CS0618
                    where U : class;
                #pragma warning restore CS0618
                """
            );

    [Test]
    public Task Fix_conditional_header_and_sibling_boundaries_with_symbol_preserve_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("REFERENCE")
            .VerifyAsync(
                """
                ↓delegate void D<T, U>()

                #if REFERENCE

                where T : class

                #else
                  where T : struct /* alternative */

                #endif

                #if REFERENCE

                where U : class
                #else
                 where U : struct /* alternative */

                #endif
                  ;↑
                """,
                """
                delegate void D<T, U>()
                #if REFERENCE
                    where T : class
                #else
                  where T : struct /* alternative */

                #endif
                #if REFERENCE
                    where U : class
                #else
                 where U : struct /* alternative */

                #endif
                  ;
                """
            );

    [Test]
    public Task Fix_conditional_header_and_sibling_boundaries_without_symbol_preserve_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>()

                #if REFERENCE

                where T : class

                #else
                  where T : struct /* alternative */

                #endif

                #if REFERENCE

                where U : class
                #else
                 where U : struct /* alternative */

                #endif
                  ;↑
                """,
                """
                delegate void D<T, U>()
                #if REFERENCE

                where T : class

                #else
                    where T : struct /* alternative */
                #endif
                #if REFERENCE

                where U : class
                #else
                    where U : struct /* alternative */

                #endif
                  ;
                """
            );

    [Test]
    public Task Fix_section_starts_preserves_final_clause_exterior_and_standalone_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>()
                where T : class
                where U : class /* trailing
                 exact */

                      /* terminator
                 unchanged */ ; // exterior


                delegate void Following();↑
                """,
                """
                delegate void D<T, U>()
                    where T : class
                    where U : class /* trailing
                 exact */

                      /* terminator
                 unchanged */ ; // exterior


                delegate void Following();
                """
            );

    [Test]
    public Task No_diagnostic_for_final_clause_exterior_gap_and_standalone_semicolon() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate void D<T>()
                where T : class

                  /* terminator */ ;
            """
        );

    [Test]
    public Task Fix_preserves_documentation_attributes_and_neighboring_declarations() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void Before();


                /// <summary>Preserve documentation.</summary>
                [System.Obsolete]
                public delegate void D<T, U>()
                where T : class
                where U : class; // trailing


                delegate void After();↑
                """,
                """
                delegate void Before();


                /// <summary>Preserve documentation.</summary>
                [System.Obsolete]
                public delegate void D<T, U>()
                    where T : class
                    where U : class; // trailing


                delegate void After();
                """
            );
}

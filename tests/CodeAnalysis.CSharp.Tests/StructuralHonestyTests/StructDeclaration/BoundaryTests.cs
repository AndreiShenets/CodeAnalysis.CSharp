using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.StructDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class BoundaryTests
{
    [Test]
    public Task Fix_section_preserves_documentation_attributes_and_declaration_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                /// <summary>
                ///   Exact documentation.
                /// </summary>
                ↓[System.Obsolete(/* attribute
                  unchanged */ "legacy")]

                  public partial struct S<T, U>
                where T : class

                where U : class

                  { }


                struct Following { }↑
                """,
                """
                /// <summary>
                ///   Exact documentation.
                /// </summary>
                [
                    System.Obsolete(/* attribute
                  unchanged */ "legacy")
                ]

                public partial struct S<T, U>
                    where T : class
                    where U : class

                  { }


                struct Following { }
                """
            );

    [Test]
    public Task Fix_equal_visual_comment_indentation_preserves_interior_bytes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓struct S<T, U>
                  /* first
                 	unchanged
                   */
                  where T : class
                  /* second
                   unchanged
                 */
                  where U : class
                { }↑
                """,
                """
                struct S<T, U>
                	/* first
                 	unchanged
                   */
                	where T : class
                	/* second
                   unchanged
                 */
                	where U : class
                { }
                """
            );

    [Test]
    public Task Fix_two_space_section_indentation_replaces_equal_length_tabs() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓struct S<T, U>
                	where T : class
                	where U : class
                { }↑
                """,
                """
                struct S<T, U>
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
                "↓struct S<T, U>\n    where T : class\n    where U : class\n{ }↑",
                "struct S<T, U>\r\n    where T : class\r\n    where U : class\n{ }"
            );

    [Test]
    public Task Fix_configured_cr_at_both_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓struct S<T, U>\r\n    where T : class\r\n    where U : class\r\n{ }↑",
                "struct S<T, U>\r    where T : class\r    where U : class\r\n{ }"
            );

    [Test]
    public Task Fix_inferred_crlf_at_introduced_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "// infer\r\n↓struct S<T, U, V> where T : class where U : class where V : class { }↑",
                "// infer\r\nstruct S<T, U, V>\r\n    where T : class\r\n    where U : class\r\n    where V : class { }"
            );

    [Test]
    public Task Fix_inferred_lf_at_introduced_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "// infer\n↓struct S<T, U, V> where T : class where U : class where V : class { }↑",
                "// infer\nstruct S<T, U, V>\n    where T : class\n    where U : class\n    where V : class { }"
            );

    [Test]
    public Task Fix_invalid_eol_setting_infers_cr_at_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "// infer\r↓struct S<T, U, V> where T : class where U : class where V : class { }↑",
                "// infer\rstruct S<T, U, V>\r    where T : class\r    where U : class\r    where V : class { }"
            );

    [Test]
    public Task Fix_lf_boundaries_preserve_directive_terminators_and_mixed_comment_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓struct S<T, U>\r\n \t \r\n  #region section  \r\n/* first\r\n text\r tail\n */\r\nwhere T : class\r\n\r\n  #endregion  \r/* second\r\n text\r tail\n */\r\nwhere U : class\r\n\r\n  { }↑",
                "struct S<T, U>\n  #region section  \r\n    /* first\r\n     text\r     tail\n     */\n    where T : class\n  #endregion  \r    /* second\r\n     text\r     tail\n     */\n    where U : class\r\n\r\n  { }"
            );

    [Test]
    public Task Fix_tab_section_comments_shift_by_visual_delta_and_saturate_at_zero() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓struct S<T, U>
                /* first
                 text	inside

                  */ /* grouped
                   tail */ where T : class
                      /* second
                  text
                 */ where U : class
                { }↑
                """,
                """
                struct S<T, U>
                	/* first
                	 text	inside

                		*/ /* grouped
                		 tail */
                	where T : class
                	/* second
                text
                */
                	where U : class
                { }
                """
            );

    [Test]
    public Task Fix_section_directives_and_disabled_text_in_first_branch() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                ↓struct S<T, U>

                  #if FIRST // header

                where T : class

                  #else
                  where T:struct /* disabled */

                  #endif

                  #if FIRST // sibling

                where U : class

                  #else
                   where U:struct /* disabled */

                  #endif

                  { }↑
                """,
                """
                struct S<T, U>
                  #if FIRST // header
                    where T : class
                  #else
                  where T:struct /* disabled */

                  #endif
                  #if FIRST // sibling
                    where U : class

                  #else
                   where U:struct /* disabled */

                  #endif

                  { }
                """
            );

    [Test]
    public Task Fix_section_directives_and_disabled_text_in_second_branch() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S<T, U>

                  #if FIRST // header

                where T : class

                  #else
                  where T:struct /* disabled */

                  #endif

                  #if FIRST // sibling

                where U : class

                  #else
                   where U:struct /* disabled */

                  #endif

                  { }↑
                """,
                """
                struct S<T, U>
                  #if FIRST // header

                where T : class

                  #else
                    where T:struct /* disabled */
                  #endif
                  #if FIRST // sibling

                where U : class

                  #else
                    where U:struct /* disabled */

                  #endif

                  { }
                """
            );

    [Test]
    public Task Fix_trailing_multiline_boundary_comments_separate_following_clauses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S<T, U> /* header
                 exact */ /* grouped */ where T : class /* sibling
                   exact */ /* grouped */ where U : class { }↑
                """,
                """
                struct S<T, U> /* header
                 exact */ /* grouped */
                    where T : class /* sibling
                   exact */ /* grouped */
                    where U : class { }
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_boundary_comments_and_multiline_final_exterior() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            struct S<T, U> /* header */ where T : class /* sibling */ where U : class /* exterior
             exact */

              { }
            """
        );

    [Test]
    public Task No_diagnostic_for_aligned_section_with_owned_comments() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            struct S<T, U> // header
                // first
                where T : class // sibling
                /* second
                 * exact */
                where U : class
            { }
            """
        );

    [Test]
    public Task Fix_section_gaps_and_comments_preserve_final_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S<T, U> // header


                // first
                  where T : class // first clause

                /* second */

                         where U : class /* exterior
                 exact */

                  { }↑
                """,
                """
                struct S<T, U> // header
                    // first
                    where T : class // first clause
                    /* second */
                    where U : class /* exterior
                 exact */

                  { }
                """
            );
}

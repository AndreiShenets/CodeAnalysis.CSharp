using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RefType;

[Skip("All current test classes are temporarily skipped.")]
public sealed class TriviaTests
{
    // Semicolon-only methods exercise ref-type trivia within normal method-header formatting.
    [Test]
    public Task No_diagnostic_for_inline_boundaries_with_block_comments() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            abstract class C
            {
                public abstract ref /* first */  readonly /* second */ int M();
                public abstract ref /* type */ int N();
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_authored_break_after_ref_only() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            abstract class C
            {
                public abstract ref
                    readonly int M();
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_authored_break_before_type_only() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            abstract class C
            {
                public abstract ref readonly
                    int M();
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_authored_breaks_at_both_boundaries() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            abstract class C
            {
                public abstract ref
                    readonly
                    int M();
                public abstract ref
                    int N();
            }
            """
        );

    [Test]
    public Task Fix_indentation_at_both_boundaries_without_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref
                readonly
                              int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref
                        readonly
                        int M();
                }
                """
            );

    [Test]
    public Task Fix_one_blank_line_at_both_boundaries_without_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref

                        readonly

                        int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref
                        readonly
                        int M();
                }
                """
            );

    [Test]
    public Task Fix_multiple_blank_lines_at_both_boundaries_without_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref


                        readonly



                        int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref
                        readonly
                        int M();
                }
                """
            );

    [Test]
    public Task Fix_whitespace_only_lines_at_both_boundaries_without_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref
                 	  	
                        readonly
                  	 	
                        int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref
                        readonly
                        int M();
                }
                """
            );

    [Test]
    public Task Fix_ref_only_keyword_type_gap_without_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref

                 	
                int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref
                        int M();
                }
                """
            );

    [Test]
    public Task Fix_trailing_line_comments_at_both_boundaries_preserves_attachment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref  // first

                readonly 	// second
                 	
                int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref  // first
                        readonly 	// second
                        int M();
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_trailing_line_comments_and_correct_continuations() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            abstract class C
            {
                public abstract ref // first
                    readonly // second
                    int M();
            }
            """
        );

    [Test]
    public Task Fix_trailing_multiline_comments_introduces_only_required_breaks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref /* first
                  irregular	interior */ readonly /* second
                 	interior */ int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref /* first
                  irregular	interior */
                        readonly /* second
                 	interior */
                        int M();
                }
                """
            );

    [Test]
    public Task Fix_trailing_multiline_comment_after_ref_preserves_inline_keyword_type_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref /* first
                   interior */ readonly  int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref /* first
                   interior */
                        readonly  int M();
                }
                """
            );

    [Test]
    public Task Fix_trailing_multiline_comment_after_readonly_preserves_inline_ref_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref  readonly /* second
                   interior */ int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref  readonly /* second
                   interior */
                        int M();
                }
                """
            );

    [Test]
    public Task Fix_standalone_line_comments_at_both_boundaries_removes_surrounding_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref

                // first

                readonly

                // second
                 	
                int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref
                        // first
                        readonly
                        // second
                        int M();
                }
                """
            );

    [Test]
    public Task Fix_standalone_block_comments_sharing_final_lines_with_following_parts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref
                /* first */ readonly
                /* second */ int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref
                        /* first */
                        readonly
                        /* second */
                        int M();
                }
                """
            );

    [Test]
    public Task Fix_standalone_multiline_comments_shifts_positive_visual_delta_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref
                  /* first
                    nested
                  end */ readonly
                 /* second
                    nested
                 end */ int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref
                        /* first
                          nested
                        end */
                        readonly
                        /* second
                           nested
                        end */
                        int M();
                }
                """
            );

    [Test]
    public Task Fix_standalone_multiline_comments_shifts_negative_delta_and_saturates_at_column_zero() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref
                            /* first
                  clamp
                              nested */ readonly
                            /* second
                zero
                   clamp
                             nested */ int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref
                        /* first
                clamp
                          nested */
                        readonly
                        /* second
                zero
                clamp
                         nested */
                        int M();
                }
                """
            );

    [Test]
    public Task Fix_standalone_comment_indentation_preserves_nonleading_tabs() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref
                /* first
                  key	value */ readonly
                /* second
                 key	value */ int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref
                        /* first
                          key	value */
                        readonly
                        /* second
                         key	value */
                        int M();
                }
                """
            );

    [Test]
    public Task Fix_adjacent_standalone_comment_sequences_share_delta_but_new_lines_restart_it() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref
                  /* first */  /* adjacent
                    nested */ /* third
                     deeper */ readonly
                   /* independent
                    nested */ /* adjacent
                      deeper */ int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref
                        /* first */  /* adjacent
                          nested */ /* third
                           deeper */
                        readonly
                        /* independent
                         nested */ /* adjacent
                           deeper */
                        int M();
                }
                """
            );

    [Test]
    public Task Fix_explicit_break_between_comments_indents_sequences_independently_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref
                  /* first
                    nested */
                            /* independent
                             nested */ readonly
                 /* second
                   nested */
                             /* independent
                              nested */ int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref
                        /* first
                          nested */
                        /* independent
                         nested */
                        readonly
                        /* second
                          nested */
                        /* independent
                         nested */
                        int M();
                }
                """
            );

    [Test]
    public Task Fix_mixed_trailing_and_standalone_comment_sequences_preserves_ownership() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref /* attached */ // first

                  /* standalone
                    nested */ /* adjacent */ readonly /* attached */ // second

                 /* standalone
                   nested */ /* adjacent */ int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref /* attached */ // first
                        /* standalone
                          nested */ /* adjacent */
                        readonly /* attached */ // second
                        /* standalone
                          nested */ /* adjacent */
                        int M();
                }
                """
            );

    [Test]
    public Task Fix_moved_readonly_retains_exact_trailing_multiline_comment_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref
                readonly 	/* attached
                  unshifted

                 	text	inside */ int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref
                        readonly 	/* attached
                  unshifted

                 	text	inside */
                        int M();
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_correct_standalone_comments_with_irregular_interiors() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            abstract class C
            {
                public abstract ref
                    /* first
             irregular
            	 text	inside */
                    readonly
                    /* second
            zero

              	blank-looking */
                    int M();
            }
            """
        );

    [Test]
    public Task Fix_preserves_mixed_comment_endings_and_blank_lines_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓abstract class C\n{\n    public abstract ref\r\n/* first\r\n  nested\r\n\r \t\n\tkey\tvalue */ readonly\r/* second\n  nested\r\n\r \t\n key\tvalue */ int M();\n}↑",
                "abstract class C\n{\n    public abstract ref\n        /* first\r\n          nested\r\n\r \t\n            key\tvalue */\n        readonly\n        /* second\n          nested\r\n\r \t\n         key\tvalue */\n        int M();\n}"
            );

    [Test]
    public Task Fix_preserves_mixed_trailing_comment_endings_and_blank_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓abstract class C\n{\n    public abstract ref /* first\n  nested\r\n\r \t\n\tkey\tvalue */ readonly /* second\r\n\r \t\n key\tvalue */ int M();\n}↑",
                "abstract class C\n{\n    public abstract ref /* first\n  nested\r\n\r \t\n\tkey\tvalue */\r\n        readonly /* second\r\n\r \t\n key\tvalue */\r\n        int M();\n}"
            );

    [Test]
    public Task Fix_preserves_directives_and_disabled_text_after_ref_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "↓abstract class C\n{\n    public abstract ref\n\n \t#if FIRST  // choice\n\nreadonly\n\n  #else \r\n disabled\r\n\n #endif  \r\r\nint M();\n}↑",
                "abstract class C\n{\n    public abstract ref\r\n \t#if FIRST  // choice\n        readonly\r\n  #else \r\n disabled\r\n\n #endif  \r        int M();\n}"
            );

    [Test]
    public Task Fix_preserves_directives_and_disabled_text_after_ref_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .WithPreprocessorSymbols()
            .VerifyAsync(
                "↓abstract class C\n{\n    public abstract ref\n\n \t#if FIRST  // choice\n disabled\n\n  #else \r\n\nreadonly\n\n #endif  \r\r\nint M();\n}↑",
                "abstract class C\n{\n    public abstract ref\r\n \t#if FIRST  // choice\n disabled\n\n  #else \r\n        readonly\r\n #endif  \r        int M();\n}"
            );

    [Test]
    public Task Fix_preserves_directives_and_disabled_text_before_type_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "↓abstract class C\n{\n    public abstract ref readonly\r\n\n \t#if FIRST  // choice\r\n\nint\r\n\n  #else \r disabled\r\n\n #endif  \n\nM();\n}↑",
                "abstract class C\n{\n    public abstract ref readonly\n \t#if FIRST  // choice\r\n        int\n  #else \r disabled\r\n\n #endif  \n        M();\n}"
            );

    [Test]
    public Task Fix_preserves_directives_and_disabled_text_before_type_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols()
            .VerifyAsync(
                "↓abstract class C\n{\n    public abstract ref readonly\r\n\n \t#if FIRST  // choice\r\n disabled\r\n\n  #else \r\r\nint\r\n\n #endif  \n\nM();\n}↑",
                "abstract class C\n{\n    public abstract ref readonly\n \t#if FIRST  // choice\r\n disabled\r\n\n  #else \r        int\n #endif  \n        M();\n}"
            );

    [Test]
    public Task Fix_trims_gaps_around_directives_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref

                 #pragma warning disable CS0618  // first

                readonly
                 	
                  #pragma warning restore CS0618  // second

                int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref
                 #pragma warning disable CS0618  // first
                        readonly
                  #pragma warning restore CS0618  // second
                        int M();
                }
                """
            );

    [Test]
    public Task Fix_mixed_lf_crlf_cr_directive_endings_at_each_owned_boundary_with_lf_configuration() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓abstract class C\n{\n    public abstract ref\r\n\n \t#pragma warning disable CS0618  // LF\n\n  #pragma warning disable CS0612  // CRLF\r\n\r\n #pragma warning restore CS0618  // CR\r\r\nreadonly\r\n\n \t#pragma warning disable CS0618  // LF\n\n  #pragma warning disable CS0612  // CRLF\r\n\r\n #pragma warning restore CS0618  // CR\r\r\nint M();\n}↑",
                "abstract class C\n{\n    public abstract ref\n \t#pragma warning disable CS0618  // LF\n  #pragma warning disable CS0612  // CRLF\r\n #pragma warning restore CS0618  // CR\r        readonly\n \t#pragma warning disable CS0618  // LF\n  #pragma warning disable CS0612  // CRLF\r\n #pragma warning restore CS0618  // CR\r        int M();\n}"
            );

    [Test]
    public Task Fix_mixed_lf_crlf_cr_directive_endings_at_each_owned_boundary_with_crlf_configuration() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓abstract class C\n{\n    public abstract ref\n\n \t#pragma warning disable CS0618  // LF\n\n  #pragma warning disable CS0612  // CRLF\r\n\r\n #pragma warning restore CS0618  // CR\r\r\nreadonly\n\n \t#pragma warning disable CS0618  // LF\n\n  #pragma warning disable CS0612  // CRLF\r\n\r\n #pragma warning restore CS0618  // CR\r\r\nint M();\n}↑",
                "abstract class C\n{\n    public abstract ref\r\n \t#pragma warning disable CS0618  // LF\n  #pragma warning disable CS0612  // CRLF\r\n #pragma warning restore CS0618  // CR\r        readonly\r\n \t#pragma warning disable CS0618  // LF\n  #pragma warning disable CS0612  // CRLF\r\n #pragma warning restore CS0618  // CR\r        int M();\n}"
            );

    [Test]
    public Task No_diagnostic_for_protected_directive_endings_and_disabled_text_with_symbol() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("crlf")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "abstract class C\n{\n    public abstract ref\r\n \t#if FIRST  // choice\n        readonly\r\n  #else \r\n disabled\r\n\n #endif  \r        int M();\n}"
            );

    [Test]
    public Task No_diagnostic_for_protected_directive_endings_and_disabled_text_without_symbol() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("crlf")
            .WithPreprocessorSymbols()
            .VerifyAsync(
                "abstract class C\n{\n    public abstract ref\r\n \t#if FIRST  // choice\n disabled\n\n  #else \r\n        readonly\r\n #endif  \r        int M();\n}"
            );

    [Test]
    public Task Fix_ref_boundaries_and_attribute_host_start_preserve_delegated_exterior_trivia_and_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    /// <summary>Keep documentation.</summary>
                    [System.Obsolete("old")]
                public delegate

                /* parent
                 irregular */ ref

                readonly
                int /* after type
                  unshifted */

                M(); // exterior


                    public delegate ref int N();
                }↑
                """,
                """
                class C
                {
                    /// <summary>Keep documentation.</summary>
                    [System.Obsolete("old")]
                    public delegate

                /* parent
                 irregular */ ref
                        readonly
                        int /* after type
                  unshifted */

                M(); // exterior


                    public delegate ref int N();
                }
                """
            );
}

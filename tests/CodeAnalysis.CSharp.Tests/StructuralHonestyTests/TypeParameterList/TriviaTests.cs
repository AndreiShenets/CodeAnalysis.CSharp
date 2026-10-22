using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterList;

[Skip("All current test classes are temporarily skipped.")]
public class TriviaTests
{
    [Test]
    public Task Fix_structural_gaps_and_whitespace_only_standalone_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<

                	
                T


                   , U,

                	
                V


                    >
                { }↑
                """,
                """
                class C<
                    T
                    ,
                    U,
                    V
                >
                { }
                """
            );

    [Test]
    public Task Fix_opener_line_comment_stays_attached_with_authored_spacing() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<  // opener

                T, U>
                { }↑
                """,
                """
                class C<  // opener
                    T,
                    U
                >
                { }
                """
            );

    [Test]
    public Task Fix_opener_block_comment_physical_span_triggers_canonical_shape() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C< /* opener
                  exact interior */ T>
                { }↑
                """,
                """
                class C< /* opener
                  exact interior */
                    T
                >
                { }
                """
            );

    [Test]
    public Task Fix_opener_single_line_block_comment_retains_token_ownership() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<   /* opener */ T,
                U>
                { }↑
                """,
                """
                class C<   /* opener */
                    T,
                    U
                >
                { }
                """
            );

    [Test]
    public Task Fix_entry_comma_and_final_trailing_comments_keep_ownership() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<
                T  /* entry */ ,  // comma

                U   // last

                    >
                { }↑
                """,
                """
                class C<
                    T  /* entry */ ,  // comma
                    U   // last
                >
                { }
                """
            );

    [Test]
    public Task Fix_standalone_comments_before_entries_and_closer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<

                // first

                T,

                /* second */ U

                    // closer

                    >
                { }↑
                """,
                """
                class C<
                    // first
                    T,
                    /* second */
                    U
                // closer
                >
                { }
                """
            );

    [Test]
    public Task Fix_standalone_comment_guards_comma_and_preserves_next_entry_separation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<
                    T

                /* separator */ , U
                >
                { }↑
                """,
                """
                class C<
                    T
                    /* separator */
                    ,
                    U
                >
                { }
                """
            );

    [Test]
    public Task Fix_positive_comment_delta_preserves_adjacent_sequence_and_blank_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<
                /* first */ /* next
                  text	with tab

                 end */ T
                >
                { }↑
                """,
                """
                class C<
                    /* first */ /* next
                      text	with tab

                     end */
                    T
                >
                { }
                """
            );

    [Test]
    public Task Fix_negative_comment_delta_saturates_at_column_zero() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<
                            /* first
                  text
                    end */
                    T
                >
                { }↑
                """,
                """
                class C<
                    /* first
                text
                end */
                    T
                >
                { }
                """
            );

    [Test]
    public Task Fix_moved_code_attached_comment_keeps_exact_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T /* trailing
                 stays

                  exact */,
                U>
                { }↑
                """,
                """
                class C<
                    T /* trailing
                 stays

                  exact */,
                    U
                >
                { }
                """
            );

    [Test]
    public Task Fix_comment_indentation_preserves_internal_mixed_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C<\n/* first\r\n  text\r end */ T\n>\n{ }↑",
                "class C<\n    /* first\r\n      text\r     end */\n    T\n>\n{ }"
            );

    [Test]
    public Task Fix_directives_and_disabled_text_with_first_branch_active() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                ↓class C<

                #if FIRST

                T

                #else
                 U

                #endif

                    >
                { }↑
                """,
                """
                class C<
                #if FIRST
                    T
                #else
                 U

                #endif
                >
                { }
                """
            );

    [Test]
    public Task Fix_directives_and_disabled_text_with_second_branch_active() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓class C<

                #if FIRST

                T

                #else
                 U

                #endif

                    >
                { }↑
                """,
                """
                class C<
                #if FIRST

                T

                #else
                    U
                #endif
                >
                { }
                """
            );

    [Test]
    public Task Fix_mixed_comments_directives_and_comma_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C< // opener

                #region Entries

                // first
                T

                #pragma warning disable CS0618

                /* comma */ , // separator

                // second
                U

                #endregion

                    /* closer */ >
                { }↑
                """,
                """
                class C< // opener
                #region Entries
                    // first
                    T
                #pragma warning disable CS0618
                    /* comma */
                    , // separator
                    // second
                    U
                #endregion
                /* closer */
                >
                { }
                """
            );

    [Test]
    public Task Fix_directive_bytes_and_all_terminating_endings_remain_exact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C<\n\n  #nullable enable  \r\n\n T,\n \t#pragma warning disable CS0618  \r\n\n U,\n  #pragma warning restore CS0618 \r V\n  #nullable restore \n\n >\n{ }↑",
                "class C<\n  #nullable enable  \r\n    T,\n \t#pragma warning disable CS0618  \r\n    U,\n  #pragma warning restore CS0618 \r    V\n  #nullable restore \n>\n{ }"
            );

    [Test]
    public Task No_diagnostic_for_canonical_comment_and_comma_ownership() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C< // opener
                /* first */
                T // entry
                // comma
                , /* separator */
                // second
                U /* last */
            // closer
            >
            { }
            """
        );
}

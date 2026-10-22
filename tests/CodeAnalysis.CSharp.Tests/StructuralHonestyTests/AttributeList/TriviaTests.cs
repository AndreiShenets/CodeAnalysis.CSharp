using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.AttributeList;

[Skip("All current test classes are temporarily skipped.")]
public class TriviaTests
{
    [Test]
    public Task Fix_structural_gaps_preserves_exact_grouping_on_both_sides_of_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[

                	
                System.CLSCompliant(true)

                ,


                System.Serializable


                ,

                	
                ]
                class C { }↑
                """,
                """
                [
                    System.CLSCompliant(true)

                    ,


                    System.Serializable
                    ,
                ]
                class C { }
                """
            );

    [Test]
    public Task No_diagnostic_for_canonical_preserved_entry_grouping() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [
                System.CLSCompliant(true),


                System.Serializable

                ,

                System.Obsolete
            ]
            class C { }
            """
        );

    [Test]
    public Task Fix_trailing_comma_guard_uses_entry_level_but_trims_closing_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[
                System.Serializable

                // trailing comma

                ,

                    // closer

                ]
                class C { }↑
                """,
                """
                [
                    System.Serializable
                    // trailing comma
                    ,
                // closer
                ]
                class C { }
                """
            );

    [Test]
    public Task Fix_opener_comments_keep_attachment_and_exact_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[  /* opener
                  exact interior */ System.CLSCompliant(true)]
                class C { }↑
                """,
                """
                [  /* opener
                  exact interior */
                    System.CLSCompliant(true)
                ]
                class C { }
                """
            );

    [Test]
    public Task Fix_single_line_opener_comment_stays_with_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[/* opener */ System.CLSCompliant(true)
                ]
                class C { }↑
                """,
                """
                [/* opener */
                    System.CLSCompliant(true)
                ]
                class C { }
                """
            );

    [Test]
    public Task Fix_opener_line_comment_trims_first_structural_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[  // opener

                System.Serializable]
                class C { }↑
                """,
                """
                [  // opener
                    System.Serializable
                ]
                class C { }
                """
            );

    [Test]
    public Task Fix_target_structural_gaps_and_owned_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[

                // target

                assembly:  /* target */

                // first

                System.CLSCompliant(true)

                    // closer

                ]↑
                """,
                """
                [
                    // target
                    assembly:  /* target */
                        // first
                        System.CLSCompliant(true)
                // closer
                ]
                """
            );

    [Test]
    public Task Fix_interentry_comments_preserve_grouping_while_closing_comments_trim_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[

                // first

                System.CLSCompliant(true)  /* entry */

                /* comma */ ,  // comma tail


                /* next */ System.Serializable // final

                    /* closer */

                ]
                class C { }↑
                """,
                """
                [
                    // first
                    System.CLSCompliant(true)  /* entry */

                    /* comma */
                    ,  // comma tail


                    /* next */
                    System.Serializable // final
                /* closer */
                ]
                class C { }
                """
            );

    [Test]
    public Task Fix_multiline_argument_preserves_delegated_argument_and_literal_bytes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete(
                  @"first
                 literal")]
                class C { }↑
                """,
                """
                [
                    System.Obsolete(
                  @"first
                 literal")
                ]
                class C { }
                """
            );

    [Test]
    public Task Fix_target_interior_remains_delegated() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[assembly
                  /* delegated */ : System.CLSCompliant(true)]↑
                """,
                """
                [assembly
                  /* delegated */ :
                    System.CLSCompliant(true)
                ]
                """
            );

    [Test]
    public Task Fix_target_after_multiline_opener_comment_keeps_detached_entry_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[ /* opener
                 exact */ assembly: System.CLSCompliant(true)]↑
                """,
                """
                [ /* opener
                 exact */
                    assembly:
                        System.CLSCompliant(true)
                ]
                """
            );

    [Test]
    public Task Fix_inline_target_trailing_comment_preserves_its_exact_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[assembly: /* target
                 exact */ System.CLSCompliant(true)]↑
                """,
                """
                [assembly: /* target
                 exact */
                    System.CLSCompliant(true)
                ]
                """
            );

    [Test]
    public Task Fix_closing_comment_negative_delta_saturates_at_column_zero() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[
                    System.Serializable
                        /* closer
                  shallow
                         deep */
                ]
                class C { }↑
                """,
                """
                [
                    System.Serializable
                /* closer
                shallow
                 deep */
                ]
                class C { }
                """
            );

    [Test]
    public Task Fix_standalone_multiline_comments_shift_without_editing_blank_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[
                /* first
                  body

                 end */ /* adjacent
                   body */ System.Serializable
                    /* closer
                       body */
                ]
                class C { }↑
                """,
                """
                [
                    /* first
                      body

                     end */ /* adjacent
                       body */
                    System.Serializable
                /* closer
                   body */
                ]
                class C { }
                """
            );

    [Test]
    public Task Fix_directives_preserve_active_first_branch_and_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                ↓[

                #if FIRST

                System.CLSCompliant(true),
                #else
                  System.Serializable,
                #endif

                System.Obsolete

                ]
                class C { }↑
                """,
                """
                [
                #if FIRST
                    System.CLSCompliant(true),
                #else
                  System.Serializable,
                #endif

                    System.Obsolete
                ]
                class C { }
                """
            );

    [Test]
    public Task Fix_directives_preserve_active_second_branch_and_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓[

                #if FIRST
                  System.CLSCompliant(true),
                #else

                System.Serializable,
                #endif

                System.Obsolete

                ]
                class C { }↑
                """,
                """
                [
                #if FIRST
                  System.CLSCompliant(true),
                #else
                    System.Serializable,
                #endif

                    System.Obsolete
                ]
                class C { }
                """
            );
}

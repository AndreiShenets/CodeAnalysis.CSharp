using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.BaseList;

[Skip("All current test classes are temporarily skipped.")]
public class TriviaTests
{
    [Test]
    public Task Fix_colon_line_comment_guards_join_and_chops_fitting_pair() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                class C
                    :  // colon-owned

                IFirst, ISecond
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                class C
                    :  // colon-owned
                    IFirst,
                    ISecond
                { }
                """
            );

    [Test]
    public Task Fix_separated_single_line_block_comment_prevents_leading_join() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                struct S
                    : /* colon-owned */

                IFirst, ISecond
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                struct S
                    : /* colon-owned */
                    IFirst,
                    ISecond
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_already_inline_single_line_block_comments() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IFirst { }
            interface ISecond { }
            interface I : /* colon */ IFirst /* entry */, /* comma */ ISecond
            { }
            """
        );

    [Test]
    public Task Fix_multiline_colon_comment_separates_code_below_mixed_comment_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                class C
                    : /* attached
                 exact */ /* adjacent */ IFirst, ISecond
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                class C
                    : /* attached
                 exact */ /* adjacent */
                    IFirst,
                    ISecond
                { }
                """
            );

    [Test]
    public Task Fix_standalone_first_entry_comment_moves_code_below_final_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                interface I
                    :

                /* first
                  detail */ IFirst, ISecond
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                interface I
                    :
                    /* first
                      detail */
                    IFirst,
                    ISecond
                { }
                """
            );

    [Test]
    public Task Fix_standalone_line_comments_follow_entries_without_accumulating_levels() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                interface IThird { }
                struct S : IFirst, // first comma

                // second

                ISecond,
                  // third
                IThird
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                interface IThird { }
                struct S : IFirst, // first comma
                    // second
                    ISecond,
                    // third
                    IThird
                { }
                """
            );

    [Test]
    public Task Fix_owned_gaps_preserves_standalone_comma_and_code_line_separation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                interface IThird { }
                interface I :

                 	
                IFirst

                ,

                ISecond,


                  	
                IThird
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                interface IThird { }
                interface I :
                    IFirst
                    ,
                    ISecond,
                    IThird
                { }
                """
            );

    [Test]
    public Task Fix_standalone_comma_with_inline_next_entry_requires_separate_entry_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                record R : IFirst
                  , ISecond;↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                record R : IFirst
                    ,
                    ISecond;
                """
            );

    [Test]
    public Task Fix_standalone_comment_guarding_comma_uses_entry_baseline_and_saturates_delta() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                class C : IFirst

                        /* comma
                  clamp */ /* adjacent
                          tail */ , ISecond
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                class C : IFirst
                    /* comma
                clamp */ /* adjacent
                      tail */
                    ,
                    ISecond
                { }
                """
            );

    [Test]
    public Task Fix_standalone_line_comment_guards_comma_without_becoming_entry_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                struct S : IFirst

                // comma

                , /* comma-owned */ ISecond
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                struct S : IFirst
                    // comma
                    , /* comma-owned */
                    ISecond
                { }
                """
            );

    [Test]
    public Task Fix_entry_trailing_multiline_comment_preserves_interior_and_separates_comma() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                interface I : IFirst  /* attached
                 exact */ , ISecond
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                interface I : IFirst  /* attached
                 exact */
                    ,
                    ISecond
                { }
                """
            );

    [Test]
    public Task Fix_comma_trailing_multiline_comment_separates_next_entry() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                interface I : IFirst, /* comma
                 exact */ /* adjacent */ ISecond
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                interface I : IFirst, /* comma
                 exact */ /* adjacent */
                    ISecond
                { }
                """
            );

    [Test]
    public Task Fix_moving_entry_keeps_attached_comment_interior_bytes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                interface IThird { }
                class C : IFirst, ISecond /* attached
                  unchanged */, IThird
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                interface IThird { }
                class C : IFirst,
                    ISecond /* attached
                  unchanged */
                    ,
                    IThird
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_canonical_guarded_first_entry_and_standalone_comma() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IFirst { }
            interface ISecond { }
            class C
                : // colon
                /* first */
                IFirst // entry
                /* comma */
                , // punctuation
                ISecond
            { }
            """
        );
}

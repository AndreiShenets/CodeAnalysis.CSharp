using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ConstructorDeclaration.Body;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public Task No_diagnostic_for_compact_empty_and_short_comment_bodies() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                C() { }
                C(int x) {}
                C(string x) { /* reserved */ }
                static C()
                { }
            }
            """
        );

    [Test]
    public Task Fix_comment_only_width_breaks_closer_without_unrelated_header_wrapping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                ↓class C
                {
                    public C(int value) { /* 123456789012345678901234567890 */ }
                }↑
                """,
                """
                class C
                {
                    public C(int value)
                    { /* 123456789012345678901234567890 */
                    }
                }
                """
            );

    [Test]
    public Task Fix_empty_multiline_body_and_guarding_comments_keep_brace_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    public
                C()

                // body
                  {

                // reserved

                         }
                }↑
                """,
                """
                class C
                {
                    public
                        C()
                    // body
                    {
                        // reserved
                    }
                }
                """
            );

    [Test]
    public Task Fix_statement_starts_preserve_grouping_and_compose_argument_normalization() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    static C() { System.Console.WriteLine(
                 "opaque");


                // group
                ; { return; } }
                }↑
                """,
                """
                class C
                {
                    static C()
                    {
                        System.Console.WriteLine(
                            "opaque"
                        );


                        // group
                        ;
                        {
                            return;
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_leading_exterior_comment_does_not_independently_move_compact_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    /* exterior
                       exact */ public C() { }
                }↑
                """,
                """
                class C
                {
                    /* exterior
                       exact */
                    public C() { }
                }
                """
            );

    [Test]
    public Task Fix_body_width_satisfied_before_initializer_or_parameter_changes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓class C
                {
                    C(int value) : base() { /* body */ }
                }↑
                """,
                """
                class C
                {
                    C(int value) : base()
                    { /* body */ }
                }
                """
            );
}

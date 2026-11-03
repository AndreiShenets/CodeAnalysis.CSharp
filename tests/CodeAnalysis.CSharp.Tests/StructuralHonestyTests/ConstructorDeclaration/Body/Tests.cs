using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ConstructorDeclaration.Body;

[Skip("Block/ArgumentList interior composition retained for #262/#259; re-enable after those owner interactions are reviewed. Constructor-owned placement is in Syntax/ConstructorDeclaration.")]
public class Tests
{
    [Test]
    public Task Fix_comment_only_width_breaks_closer_without_unrelated_header_wrapping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
}

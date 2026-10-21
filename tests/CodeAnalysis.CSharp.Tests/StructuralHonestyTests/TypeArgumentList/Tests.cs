using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;

public class Tests
{
    [Test]
    public Task No_diagnostic_for_inline_comments_without_physical_breaks() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                System.Tuple< /* opener */ int /* entry */ , /* comma */ string /* last */ > value;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_short_single_line_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                System.Tuple<int, string, long, bool, byte> value;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_single_entry_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                System.Tuple<
                    int
                > value;
            }
            """
        );

    [Test]
    public Task Diagnostic_for_partial_multiline_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓class C
            {
                System.Tuple<int,
            string> value;
            }↑
            """
        );

    [Test]
    public Task Fix_single_entry_multiline_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<int
                > value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<
                        int
                    > value;
                }
                """
            );

    [Test]
    public Task Fix_partial_multiline_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Collections.Generic.Dictionary<int,
                string> value;
                }↑
                """,
                """
                class C
                {
                    System.Collections.Generic.Dictionary<
                        int,
                        string
                    > value;
                }
                """
            );
}

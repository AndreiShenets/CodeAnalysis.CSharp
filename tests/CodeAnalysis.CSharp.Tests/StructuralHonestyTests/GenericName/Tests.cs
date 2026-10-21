using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.GenericName;

public class Tests
{
    [Test]
    public Task No_diagnostic_for_inline_guarded_attachment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                System.Tuple /* guard */  <int> value;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_protected_detachment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                System.Tuple // guard
                    <int> value;
            }
            """
        );

    [Test]
    public Task Fix_child_list_at_exhausted_width_preserves_identifier_attachment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(10)
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple <
                 int,
                          string> descriptiveFieldName;
                }↑
                """,
                """
                class C
                {
                    System.Tuple <
                        int,
                        string
                    > descriptiveFieldName;
                }
                """
            );

    [Test]
    public Task Diagnostic_for_whitespace_detached_opener() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓class C
            {
                System.Tuple
                    <int> value;
            }↑
            """
        );

    [Test]
    public Task Fix_joins_whitespace_only_opener_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple


                  <int> value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<int> value;
                }
                """
            );
}

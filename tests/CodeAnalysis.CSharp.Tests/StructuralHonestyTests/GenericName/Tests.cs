using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.GenericName;

public class Tests
{
    [Test]
    public Task No_diagnostic_for_inline_guarded_attachment() =>
        NameOnlyAnalyzer.VerifyAsync(
            """
            class C
            {
                System.Tuple /* guard */  <int> value;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_protected_detachment() =>
        NameOnlyAnalyzer.VerifyAsync(
            """
            class C
            {
                System.Tuple // guard
                    <int> value;
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_width_or_child_interior_only() =>
        NameOnlyAnalyzer.CreateTest()
            .WithMaxLineLength(10)
            .VerifyAsync(
                """
                class C
                {
                    System.Tuple <
                 int,
                          string> descriptiveFieldName;
                }
                """
            );

    [Test]
    public Task Diagnostic_for_whitespace_detached_opener() =>
        NameOnlyAnalyzer.VerifyAsync(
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
        T<NameOnlyAnalyzer, KindOnlyFixProvider<NameOnlyAnalyzer>>.CreateTest()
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

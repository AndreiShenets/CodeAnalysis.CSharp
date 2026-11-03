using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ConstructorDeclaration.Header;

[Skip("Arrow/ArgumentList interior composition retained for #260/#259; re-enable after the owning interactions are reviewed. Constructor-owned layout is in Syntax/ConstructorDeclaration.")]
public class Tests
{
    [Test]
    public Task Fix_parameter_width_then_initializer_and_arrow_placement_in_one_application() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                ↓class C
                {
                    public C(int first, int second, int third) : base() => // body
                        System.GC.KeepAlive(this);
                }↑
                """,
                """
                class C
                {
                    public C(
                        int first,
                        int second,
                        int third
                    )
                        : base()
                        => // body
                            System.GC.KeepAlive(
                                this
                            );
                }
                """
            );
}

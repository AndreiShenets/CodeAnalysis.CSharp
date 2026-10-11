using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ArgumentList;

public class Tests
{
    [Test]
    public Task Fix_initializer_argument_boundaries_after_parent_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    ↓public C(string message, System.Exception inner) : base(
                message, inner) { }↑
                }
                """,
                """
                class C : System.Exception
                {
                    public C(string message, System.Exception inner)
                        : base(
                            message,
                            inner
                        )
                    { }
                }
                """
            );
}

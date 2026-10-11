using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ConstructorInitializer;

public class Tests
{
    [Test]
    public Task Fix_trailing_colon_and_protected_argument_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓C() :

                base // arguments

                  () { }↑
                }
                """,
                """
                class C
                {
                    C() :
                        base // arguments
                        ()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_continued_name_keeps_initializer_at_flat_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓public
                 C() : base() { }↑
                }
                """,
                """
                class C
                {
                    public
                        C()
                        : base()
                    { }
                }
                """
            );
}

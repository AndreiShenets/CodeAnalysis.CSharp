using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ConstructorDeclaration.Header;

public class Tests
{
    [Test]
    public Task Fix_extern_header_and_guarded_standalone_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                 ↓public

                extern
                C()

                         /* terminator */ ;↑
                }
                """,
                """
                class C
                {
                    public
                        extern
                        C()
                    /* terminator */
                    ;
                }
                """
            );

    [Test]
    public Task Fix_continued_name_parameters_and_compact_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓public
                 C(
                int value
                ) { }↑
                }
                """,
                """
                class C
                {
                    public
                        C(
                            int value
                        )
                    { }
                }
                """
            );
}

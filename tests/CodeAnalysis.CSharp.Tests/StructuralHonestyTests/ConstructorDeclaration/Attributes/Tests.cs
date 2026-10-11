using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ConstructorDeclaration.Attributes;

public class Tests
{
    [Test]
    public Task Fix_body_only_multiline_separates_attributes_at_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] C()
                    { }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    C()
                    { }
                }
                """
            );
}

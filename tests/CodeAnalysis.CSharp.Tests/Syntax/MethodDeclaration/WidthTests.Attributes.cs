using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.MethodDeclaration;

public partial class WidthTests
{
    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 30,
        ExplicitUniqueAttribute = "Exterior separation must stop before moving an arrow body"
    )]
    public Task Fix_exterior_before_method_arrow_width_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] int M() => 0;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    int M() => 0;
                }
                """
            );
}

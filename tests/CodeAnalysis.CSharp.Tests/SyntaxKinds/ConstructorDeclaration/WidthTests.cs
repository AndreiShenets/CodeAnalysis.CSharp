using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.ConstructorDeclaration;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(ConstructorInitializerSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Empty
    )]
    public Task Fix_this_initializer_placement_suffices_before_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    C() { }

                    ↓public C(int value) : this()
                    { }↑
                }
                """,
                """
                class C
                {
                    C() { }

                    public C(int value)
                        : this()
                    { }
                }
                """
            );
}

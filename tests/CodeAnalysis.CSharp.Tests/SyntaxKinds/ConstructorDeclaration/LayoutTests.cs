using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.ConstructorDeclaration;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ConstructorInitializerSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_canonical_multiline_initializer_moves_below_signature() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    C(int x, int y) { }

                    ↓public C() : this(
                            1,
                            2
                        )
                    { }↑
                }
                """,
                """
                class C
                {
                    C(int x, int y) { }

                    public C()
                        : this(
                            1,
                            2
                        )
                    { }
                }
                """
            );
}

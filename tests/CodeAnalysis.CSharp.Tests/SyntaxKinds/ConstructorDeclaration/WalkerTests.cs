using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.ConstructorDeclaration;

public class WalkerTests
{
    [Test]
    public async Task Continued_name_keeps_initializer_and_body_at_owner_baselines()
    {
        ConstructorInitializerSyntax initializer =
            CSharpSyntaxTree.ParseFirst<ConstructorInitializerSyntax>(
                """
                class C
                {
                    public
                        C()
                        : this(
                            1,
                            2
                        )
                    { }

                    C(int x, int y) { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        ConstructorDeclarationSyntax node = (ConstructorDeclarationSyntax)initializer.Parent!;

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(initializer)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ParameterList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Body!)).IsEqualTo(1u);
    }
}

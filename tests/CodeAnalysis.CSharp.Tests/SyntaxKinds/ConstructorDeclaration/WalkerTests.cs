using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.ConstructorDeclaration;

public class WalkerTests
{
    [Test]
    public async Task Continued_name_keeps_this_initializer_and_argument_closer_at_flat_baseline()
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
        await Assert.That(walker.GetIndentCount(initializer.ColonToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(initializer.ThisOrBaseKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(initializer.ArgumentList.OpenParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(initializer.ArgumentList.Arguments[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(initializer.ArgumentList.Arguments[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(initializer.ArgumentList.CloseParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Body!)).IsEqualTo(1u);
    }
}

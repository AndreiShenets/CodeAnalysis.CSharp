using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ImplicitArrayCreationExpression;

public class WalkerTests
{
    [Test]
    public async Task Separated_initializer_uses_creation_baseline()
    {
        ImplicitArrayCreationExpressionSyntax creation =
            CSharpSyntaxTree.ParseFirst<ImplicitArrayCreationExpressionSyntax>(
                """
                class C
                {
                    int[] value =
                        new[]
                            {
                    1
                            };
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(creation)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(creation.Initializer)).IsEqualTo(2u);
    }
}

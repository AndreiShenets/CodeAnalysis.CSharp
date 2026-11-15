using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ImplicitObjectCreationExpression;

public class WalkerTests
{
    [Test]
    public async Task Separated_opener_and_initializer_use_creation_relative_levels()
    {
        ImplicitObjectCreationExpressionSyntax creation =
            CSharpSyntaxTree.ParseFirst<ImplicitObjectCreationExpressionSyntax>(
                """
                class P
                {
                    public P(int a) { }

                    public int A { get; set; }
                }

                class C
                {
                    P value =
                        new // keep
                (1)
                { A = 2 };
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(creation)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(creation.ArgumentList)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(creation.Initializer)).IsEqualTo(2u);
    }
}

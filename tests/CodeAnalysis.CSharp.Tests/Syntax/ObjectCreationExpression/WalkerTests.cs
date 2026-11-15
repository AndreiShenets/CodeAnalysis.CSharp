using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ObjectCreationExpression;

public class WalkerTests
{
    [Test]
    public async Task Separated_type_opener_and_initializer_use_creation_relative_levels()
    {
        ObjectCreationExpressionSyntax creation =
            CSharpSyntaxTree.ParseFirst<ObjectCreationExpressionSyntax>(
                """
                class P
                {
                    public P(int a) { }

                    public int A { get; set; }
                }

                class C
                {
                    object value =
                        new // keep
                P // keep
                (1)
                { A = 2 };
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(creation)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(creation.Type)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(creation.ArgumentList)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(creation.Initializer)).IsEqualTo(2u);
    }
}

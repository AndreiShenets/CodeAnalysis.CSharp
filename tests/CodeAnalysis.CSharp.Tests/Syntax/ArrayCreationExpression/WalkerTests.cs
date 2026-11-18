using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArrayCreationExpression;

public class WalkerTests
{
    [Test]
    public async Task Separated_initializer_uses_creation_baseline()
    {
        ArrayCreationExpressionSyntax creation =
            CSharpSyntaxTree.ParseFirst<ArrayCreationExpressionSyntax>(
                """
                class C
                {
                    int[] value =
                        new int[]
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

    [Test]
    public async Task Separated_type_uses_creation_continuation()
    {
        ArrayCreationExpressionSyntax creation =
            CSharpSyntaxTree.ParseFirst<ArrayCreationExpressionSyntax>(
                """
                class C
                {
                    int[] value =
                        new // keep
                int[3];
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(creation)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(creation.Type)).IsEqualTo(3u);
    }
}

using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExpressionElement;

public class WalkerTests
{
    [Test]
    public async Task GetIndentCount_passes_entry_baseline_through_wrapper_to_expression()
    {
        ExpressionElementSyntax element =
            CSharpSyntaxTree.ParseFirst<ExpressionElementSyntax>(
                """
                class C
                {
                    int[] values =
                        [
                1
                        ];
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(element)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(element.Expression)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(element.Expression.GetFirstToken())).IsEqualTo(3u);
    }
}

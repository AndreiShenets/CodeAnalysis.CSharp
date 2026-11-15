using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConditionalAccessExpression;

public class WalkerTests
{
    [Test]
    public async Task Separated_question_uses_chain_start_plus_one_and_only_a_separated_binding_continues_its_line()
    {
        ConditionalAccessExpressionSyntax[] accesses =
            CSharpSyntaxTree.ParseText(
                    """
                    class C
                    {
                        void M()
                        {
                            var value =
                                items.FilterBy(value)
                                          ?.OrderBy(value)
                              ? // keep
                         .ThenBy(value);
                        }
                    }
                    """
                )
                .GetRoot()
                .DescendantNodes()
                .OfType<ConditionalAccessExpressionSyntax>()
                .ToArray();

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(accesses[0].OperatorToken)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(accesses[0].WhenNotNull)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(accesses[1].OperatorToken)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(accesses[1].WhenNotNull)).IsEqualTo(5u);
    }
}

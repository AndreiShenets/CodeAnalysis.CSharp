using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InvocationExpression;

public class WalkerTests
{
    [Test]
    public async Task Protected_opener_continues_the_callee_last_line()
    {
        ArgumentListSyntax[] lists =
            CSharpSyntaxTree.ParseText(
                    """
                    class C
                    {
                        void M(int value)
                        {
                            System.Math.Abs // guard
                            (value);

                            value
                                .CompareTo // guard
                            (
                            value
                            );
                        }
                    }
                    """
                )
                .GetRoot()
                .DescendantNodes()
                .OfType<ArgumentListSyntax>()
                .ToArray();

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(lists[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(lists[1])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(lists[1].Arguments[0])).IsEqualTo(5u);
        await Assert.That(walker.GetIndentCount(lists[1].CloseParenToken)).IsEqualTo(4u);
    }
}

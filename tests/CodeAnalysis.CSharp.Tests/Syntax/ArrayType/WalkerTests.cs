using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArrayType;

public class WalkerTests
{
    [Test]
    public async Task GetIndentCount_for_ranks_uses_type_baseline_or_plus_one_when_separated()
    {
        ArrayTypeSyntax[] types =
            CSharpSyntaxTree.ParseText(
                    """
                    class C
                    {
                        int[][,] attached;

                        int // first
                    [] // second
                            [,] guarded;

                        public
                            int // result type
                    [] M() => null;
                    }
                    """
                )
                .GetRoot()
                .DescendantNodes()
                .OfType<ArrayTypeSyntax>()
                .ToArray();

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(types[0].RankSpecifiers[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(types[0].RankSpecifiers[1])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(types[1].RankSpecifiers[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(types[1].RankSpecifiers[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(types[2])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(types[2].RankSpecifiers[0])).IsEqualTo(3u);
    }
}

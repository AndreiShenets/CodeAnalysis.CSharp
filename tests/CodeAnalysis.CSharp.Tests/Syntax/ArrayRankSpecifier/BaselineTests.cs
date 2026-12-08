using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArrayRankSpecifier;

public class BaselineTests
{
    [Test]
    public async Task GetIndentCount_for_sizes_and_commas_uses_rank_plus_one_and_closer_rank_level()
    {
        ArrayRankSpecifierSyntax[] ranks =
            CSharpSyntaxTree
                .ParseText(
                    """
                    class C
                    {
                        int[,] sized =
                            new int[2,
                    3];

                        int[, // keep
                    ,
                    ] omitted;
                    }
                    """
                )
                .GetRoot()
                .DescendantNodes()
                .OfType<ArrayRankSpecifierSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        ArrayRankSpecifierSyntax sized = ranks[1];
        ArrayRankSpecifierSyntax omitted = ranks[2];

        await Assert.That(baselines.GetBaseline(sized))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(sized.Sizes[0]))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(sized.Sizes[1]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(sized.Sizes.GetSeparator(0)))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(sized.CloseBracketToken))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(omitted))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(omitted.Sizes.GetSeparator(1)))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(omitted.CloseBracketToken))
            .IsEqualTo(1u);
    }
}

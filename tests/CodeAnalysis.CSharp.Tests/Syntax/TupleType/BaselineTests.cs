using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TupleType;

public class BaselineTests
{
    [Test]
    public async Task GetIndentCount_for_elements_and_commas_uses_line_baseline_plus_one_and_closer_line_baseline()
    {
        TupleTypeSyntax[] tuples =
            CSharpSyntaxTree
                .ParseText(
                    """
                    class C
                    {
                        (
                    int First
                    ,
                    long Second
                                ) field;

                        System.Type type =
                            typeof((
                    int,
                    long
                    ));
                    }
                    """
                )
                .GetRoot()
                .DescendantNodes()
                .OfType<TupleTypeSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(tuples[0]))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(tuples[0].Elements[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(tuples[0].Elements.GetSeparator(0)))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(tuples[0].Elements[1]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(tuples[0].CloseParenToken))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(tuples[1].Elements[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(tuples[1].Elements[1]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(tuples[1].CloseParenToken))
            .IsEqualTo(2u);
    }
}

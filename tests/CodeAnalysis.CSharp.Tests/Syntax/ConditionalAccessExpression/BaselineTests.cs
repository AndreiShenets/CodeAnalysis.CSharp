using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConditionalAccessExpression;

public class BaselineTests
{
    [Test]
    public async Task Separated_question_uses_chain_start_plus_one_and_a_separated_binding_keeps_its_level()
    {
        ConditionalAccessExpressionSyntax[] accesses =
            CSharpSyntaxTree
                .ParseText(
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

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(accesses[0].OperatorToken))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(accesses[0].WhenNotNull))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(accesses[1].OperatorToken))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(accesses[1].WhenNotNull))
            .IsEqualTo(4u);
    }
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CollectionExpression;

public class BaselineTests
{
    [Test]
    public async Task Brackets_use_value_baseline_while_entries_and_commas_use_one_more_level()
    {
        CollectionExpressionSyntax collection =
            CSharpSyntaxTree.ParseFirst<CollectionExpressionSyntax>(
                """
                class C
                {
                    int[] values =
                        [
                1
                ,
                2
                            ];
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(collection))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(collection.OpenBracketToken))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(collection.Elements[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(collection.Elements.GetSeparator(0)))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(collection.Elements[1]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(collection.CloseBracketToken))
            .IsEqualTo(2u);
    }
}

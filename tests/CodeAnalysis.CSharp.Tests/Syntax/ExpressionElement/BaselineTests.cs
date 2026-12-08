using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExpressionElement;

public class BaselineTests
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(element))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(element.Expression))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(element.Expression.GetFirstToken()))
            .IsEqualTo(3u);
    }
}

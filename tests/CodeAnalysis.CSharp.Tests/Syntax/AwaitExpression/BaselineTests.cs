using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AwaitExpression;

public class BaselineTests
{
    [Test]
    public async Task Inline_await_after_return_shares_statement_baseline_and_guarded_operand_adds_one_level()
    {
        AwaitExpressionSyntax expression =
            CSharpSyntaxTree.ParseFirst<AwaitExpressionSyntax>(
                """
                class C
                {
                    async System.Threading.Tasks.Task<int> M(System.Threading.Tasks.Task<int> t)
                    {
                        return await // keep
                            t;
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(expression))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(expression.Expression))
            .IsEqualTo(3u);
    }

    [Test]
    public async Task Guarded_operand_after_separated_await_adds_one_level_to_the_await_line()
    {
        AwaitExpressionSyntax expression =
            CSharpSyntaxTree.ParseFirst<AwaitExpressionSyntax>(
                """
                class C
                {
                    async System.Threading.Tasks.Task<int> M(System.Threading.Tasks.Task<int> t)
                    {
                        return
                            await // keep
                                t;
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(expression))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(expression.Expression))
            .IsEqualTo(4u);
    }
}

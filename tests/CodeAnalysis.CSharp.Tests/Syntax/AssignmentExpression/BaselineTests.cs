using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AssignmentExpression;

public class BaselineTests
{
    [Test]
    public async Task Chained_targets_after_the_first_share_the_outermost_continuation_level()
    {
        ExpressionStatementSyntax statement =
            CSharpSyntaxTree.ParseFirst<ExpressionStatementSyntax>(
                """
                class C
                {
                    void M(int first, int second, int third)
                    {
                        first =
                            second =
                            third =
                                1;
                    }
                }
                """
            );

        AssignmentExpressionSyntax first = (AssignmentExpressionSyntax)statement.Expression;
        AssignmentExpressionSyntax second = (AssignmentExpressionSyntax)first.Right;
        AssignmentExpressionSyntax third = (AssignmentExpressionSyntax)second.Right;

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(first))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(second))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(third))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(third.Right))
            .IsEqualTo(4u);
    }
}

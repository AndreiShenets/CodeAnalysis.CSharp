using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SwitchExpressionArm;

public class BaselineTests
{
    [Test]
    public async Task Separated_when_clause_arrow_and_result_add_one_level_while_guarded_result_adds_two()
    {
        SwitchExpressionSyntax switchExpression =
            CSharpSyntaxTree.ParseFirst<SwitchExpressionSyntax>(
                """
                class C
                {
                    string M(int x) =>
                        x switch
                        {
                            int n
                    when n > 0
                                        => "a",

                            1 =>
                        "b",

                            2
                                => // c
                            "c",
                        };
                }
                """
            );

        SwitchExpressionArmSyntax separatedWhen = switchExpression.Arms[0];
        SwitchExpressionArmSyntax trailing = switchExpression.Arms[1];
        SwitchExpressionArmSyntax guardedLeading = switchExpression.Arms[2];

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(separatedWhen))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(separatedWhen.WhenClause))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(separatedWhen.EqualsGreaterThanToken))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(trailing.Expression))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(guardedLeading.EqualsGreaterThanToken))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(guardedLeading.Expression))
            .IsEqualTo(5u);
    }
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SwitchExpression;

public class BaselineTests
{
    [Test]
    public async Task Separated_switch_and_braces_continue_one_level_in_while_arms_add_one_more()
    {
        SwitchExpressionSyntax switchExpression =
            CSharpSyntaxTree.ParseFirst<SwitchExpressionSyntax>(
                """
                class C
                {
                    static int Create(int a) => a;

                    string M(int x) =>
                        Create(
                            x
                        )
                            switch
                                {
                        1 => "a",
                                    _ => "b"
                            };
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(switchExpression))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(switchExpression.SwitchKeyword))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(switchExpression.OpenBraceToken))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(switchExpression.Arms[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(switchExpression.Arms[1]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(switchExpression.CloseBraceToken))
            .IsEqualTo(2u);

        StructuralBaselines nonCompat = new(dotnetFormatCompatibility: false);

        await Assert
            .That(nonCompat.GetBaseline(switchExpression.OpenBraceToken))
            .IsEqualTo(3u);

        await Assert
            .That(nonCompat.GetBaseline(switchExpression.Arms[0]))
            .IsEqualTo(4u);

        await Assert
            .That(nonCompat.GetBaseline(switchExpression.CloseBraceToken))
            .IsEqualTo(3u);
    }
}

using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SwitchExpression;

public class WalkerTests
{
    [Test]
    public async Task Separated_switch_and_braces_use_expression_baseline_while_arms_add_one_level()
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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(switchExpression)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(switchExpression.SwitchKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(switchExpression.OpenBraceToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(switchExpression.Arms[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(switchExpression.Arms[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(switchExpression.CloseBraceToken)).IsEqualTo(2u);
    }
}

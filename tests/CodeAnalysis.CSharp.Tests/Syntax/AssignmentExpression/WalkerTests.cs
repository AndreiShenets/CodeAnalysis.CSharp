using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AssignmentExpression;

public class WalkerTests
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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(first)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(second)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(third)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(third.Right)).IsEqualTo(4u);
    }
}

using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParenthesizedExpression;

public class WalkerTests
{
    [Test]
    public async Task Separated_content_uses_baseline_plus_one_and_separated_close_paren_uses_parentheses_baseline()
    {
        ParenthesizedExpressionSyntax parentheses =
            CSharpSyntaxTree.ParseFirst<ParenthesizedExpressionSyntax>(
                """
                class C
                {
                    bool M(bool isA, bool isB)
                    {
                        return (
                            isA || isB
                        );
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(parentheses)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(parentheses.Expression)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(parentheses.CloseParenToken)).IsEqualTo(2u);
    }
}

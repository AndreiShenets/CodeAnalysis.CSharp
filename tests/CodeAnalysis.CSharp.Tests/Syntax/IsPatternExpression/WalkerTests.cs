using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.IsPatternExpression;

public class WalkerTests
{
    [Test]
    public async Task Separated_is_uses_one_more_level_and_joined_pattern_uses_its_line_baseline()
    {
        IsPatternExpressionSyntax expression =
            CSharpSyntaxTree.ParseFirst<IsPatternExpressionSyntax>(
                """
                class C
                {
                    bool M(string s)
                    {
                        return s
                is {
                                Length: > 0
                            };
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(expression)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(expression.IsKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(expression.Pattern)).IsEqualTo(3u);
    }

    [Test]
    public async Task Pattern_after_guarded_trailing_is_uses_one_more_level()
    {
        IsPatternExpressionSyntax expression =
            CSharpSyntaxTree.ParseFirst<IsPatternExpressionSyntax>(
                """
                class C
                {
                    bool M(object o)
                    {
                        return o is // why
                null;
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(expression.Pattern)).IsEqualTo(3u);
    }
}

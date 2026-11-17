using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PositionalPatternClause;

public class WalkerTests
{
    [Test]
    public async Task Parentheses_use_pattern_baseline_while_subpatterns_and_commas_use_one_more_level()
    {
        PositionalPatternClauseSyntax clause =
            CSharpSyntaxTree.ParseFirst<PositionalPatternClauseSyntax>(
                """
                record Point(int X, int Y);

                class C
                {
                    string M(Point point) =>
                        point switch
                        {
                            Point(
                X: 1
                ,
                Y: 2
                        )
                                => "a",

                            _ => "b"
                        };
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(clause)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(clause.Subpatterns[0])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(clause.Subpatterns.GetSeparator(0))).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(clause.Subpatterns[1])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(clause.CloseParenToken)).IsEqualTo(3u);
    }
}

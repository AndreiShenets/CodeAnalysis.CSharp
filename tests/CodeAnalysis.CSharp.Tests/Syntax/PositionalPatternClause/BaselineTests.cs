using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PositionalPatternClause;

public class BaselineTests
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(clause))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(clause.Subpatterns[0]))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(clause.Subpatterns.GetSeparator(0)))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(clause.Subpatterns[1]))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(clause.CloseParenToken))
            .IsEqualTo(3u);
    }
}

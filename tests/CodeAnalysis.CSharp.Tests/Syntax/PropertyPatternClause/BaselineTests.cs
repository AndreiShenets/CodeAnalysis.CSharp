using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PropertyPatternClause;

public class BaselineTests
{
    [Test]
    public async Task Braces_use_pattern_baseline_while_entries_and_commas_use_one_more_level()
    {
        PropertyPatternClauseSyntax clause =
            CSharpSyntaxTree.ParseFirst<PropertyPatternClauseSyntax>(
                """
                class C
                {
                    string M(string s) =>
                        s switch
                        {
                            string {
                Length: 1
                ,
                Length: 2
                        }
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
            .That(baselines.GetBaseline(clause.OpenBraceToken))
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
            .That(baselines.GetBaseline(clause.CloseBraceToken))
            .IsEqualTo(3u);
    }
}

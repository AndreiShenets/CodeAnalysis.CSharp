using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PropertyPatternClause;

public class WalkerTests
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
                            string
                {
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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(clause)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(clause.OpenBraceToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(clause.Subpatterns[0])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(clause.Subpatterns.GetSeparator(0))).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(clause.Subpatterns[1])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(clause.CloseBraceToken)).IsEqualTo(3u);
    }
}

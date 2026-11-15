using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.WhenClause;

public class WalkerTests
{
    [Test]
    public async Task Separated_condition_adds_one_level_to_label_hosted_clause()
    {
        WhenClauseSyntax whenClause =
            CSharpSyntaxTree.ParseFirst<WhenClauseSyntax>(
                """
                class C
                {
                    void M(int value)
                    {
                        switch (value)
                        {
                            case int x
                            when
                    x > 0
                            :
                                break;
                        }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(whenClause)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(whenClause.Condition)).IsEqualTo(4u);
    }

    [Test]
    public async Task Separated_condition_adds_one_level_to_separated_arm_clause()
    {
        WhenClauseSyntax whenClause =
            CSharpSyntaxTree.ParseFirst<WhenClauseSyntax>(
                """
                class C
                {
                    string M(int x) =>
                        x switch
                        {
                            int n
                                when
                            n > 0
                                => "a",

                            _ => "b"
                        };
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(whenClause)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(whenClause.Condition)).IsEqualTo(5u);
    }
}

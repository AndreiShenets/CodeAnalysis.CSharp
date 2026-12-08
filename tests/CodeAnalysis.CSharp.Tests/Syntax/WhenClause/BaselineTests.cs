using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.WhenClause;

public class BaselineTests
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(whenClause))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(whenClause.Condition))
            .IsEqualTo(4u);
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(whenClause))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(whenClause.Condition))
            .IsEqualTo(5u);
    }
}

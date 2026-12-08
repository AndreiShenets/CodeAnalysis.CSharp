using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Subpattern;

public class BaselineTests
{
    [Test]
    public async Task Guarded_pattern_uses_subpattern_baseline_plus_one()
    {
        SubpatternSyntax subpattern =
            CSharpSyntaxTree.ParseFirst<SubpatternSyntax>(
                """
                class P
                {
                    public int A;
                }

                class C
                {
                    string M(P p) =>
                        p switch
                        {
                            {
                                A: // keep
                1
                            }
                                => "a",

                            _ => "b"
                        };
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(subpattern))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(subpattern.Pattern))
            .IsEqualTo(5u);
    }
}

using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Subpattern;

public class WalkerTests
{
    [Test]
    public async Task Separated_pattern_uses_subpattern_baseline_plus_one()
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
                                A:
                1
                            }
                                => "a",

                            _ => "b"
                        };
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(subpattern)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(subpattern.Pattern)).IsEqualTo(5u);
    }
}

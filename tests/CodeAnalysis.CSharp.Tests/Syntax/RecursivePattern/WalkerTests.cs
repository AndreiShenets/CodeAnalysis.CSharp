using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RecursivePattern;

public class WalkerTests
{
    [Test]
    public async Task Separated_positional_clause_and_designation_use_one_more_level_while_braces_use_pattern_baseline()
    {
        RecursivePatternSyntax pattern =
            CSharpSyntaxTree.ParseFirst<RecursivePatternSyntax>(
                """
                record Point(int X, int Y);

                class C
                {
                    string M(object o) =>
                        o switch
                        {
                            Point
                (1, 2)
                {
                                X: 1
                            }
                point
                                => "a",

                            _ => "b"
                        };
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(pattern)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(pattern.PositionalPatternClause)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(pattern.PropertyPatternClause)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(pattern.Designation)).IsEqualTo(4u);
    }
}

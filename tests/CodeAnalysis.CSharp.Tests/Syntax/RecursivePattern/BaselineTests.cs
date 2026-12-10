using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RecursivePattern;

public class BaselineTests
{
    [Test]
    public async Task Separated_clauses_and_designation_use_one_more_level()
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(pattern))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(pattern.PositionalPatternClause))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(pattern.PropertyPatternClause))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(pattern.Designation))
            .IsEqualTo(4u);

        StructuralBaselines nonCompat = new(dotnetFormatCompatibility: false);

        await Assert
            .That(nonCompat.GetBaseline(pattern.PropertyPatternClause))
            .IsEqualTo(4u);
    }
}

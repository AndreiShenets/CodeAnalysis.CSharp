using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ListPattern;

public class BaselineTests
{
    [Test]
    public async Task Brackets_use_pattern_baseline_while_entries_commas_and_separated_designation_use_one_more_level()
    {
        ListPatternSyntax list =
            CSharpSyntaxTree.ParseFirst<ListPatternSyntax>(
                """
                class C
                {
                    string M(int[] values) =>
                        values switch
                        {
                            [
                1
                ,
                .. var rest
                        ]
                items
                                => "a",

                            _ => "b"
                        };
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(list.OpenBracketToken))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(list.Patterns[0]))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(list.Patterns.GetSeparator(0)))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(list.Patterns[1]))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(list.CloseBracketToken))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(list.Designation))
            .IsEqualTo(4u);
    }
}

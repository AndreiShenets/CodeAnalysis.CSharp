using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ListPattern;

public class WalkerTests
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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(list)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.OpenBracketToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.Patterns[0])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(list.Patterns.GetSeparator(0))).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(list.Patterns[1])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(list.CloseBracketToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(list.Designation)).IsEqualTo(4u);
    }
}

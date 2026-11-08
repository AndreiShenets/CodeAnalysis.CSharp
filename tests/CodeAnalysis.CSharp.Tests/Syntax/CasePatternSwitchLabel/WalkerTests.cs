using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CasePatternSwitchLabel;

public class WalkerTests
{
    [Test]
    public async Task Separated_pattern_adds_one_level_while_when_clause_and_colon_stay_at_label_baseline()
    {
        CasePatternSwitchLabelSyntax label =
            CSharpSyntaxTree.ParseFirst<CasePatternSwitchLabelSyntax>(
                """
                class C
                {
                    void M(int value)
                    {
                        switch (value)
                        {
                            case
                                int x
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

        await Assert.That(walker.GetIndentCount(label)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(label.Pattern)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(label.WhenClause)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(label.ColonToken)).IsEqualTo(3u);
    }
}

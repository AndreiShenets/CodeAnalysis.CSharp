using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CaseSwitchLabel;

public class WalkerTests
{
    [Test]
    public async Task Separated_value_adds_one_level_while_colon_stays_at_label_baseline()
    {
        CaseSwitchLabelSyntax label =
            CSharpSyntaxTree.ParseFirst<CaseSwitchLabelSyntax>(
                """
                class C
                {
                    void M(int value)
                    {
                        switch (value)
                        {
                            case
                                1
                            :
                                break;
                        }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(label)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(label.Value)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(label.ColonToken)).IsEqualTo(3u);
    }
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CaseSwitchLabel;

public class BaselineTests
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(label))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(label.Value))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(label.ColonToken))
            .IsEqualTo(3u);
    }
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SwitchSection;

public class BaselineTests
{
    [Test]
    public async Task Later_labels_use_section_baseline_while_statements_including_blocks_add_one_level()
    {
        SwitchSectionSyntax section =
            CSharpSyntaxTree.ParseFirst<SwitchSectionSyntax>(
                """
                class C
                {
                    void M(int value)
                    {
                        switch (value)
                        {
                            case 1:
                            case 2:
                                {
                                    M(value);
                                }

                                break;
                        }
                    }
                }
                """
            );

        StructuralBaselines baselines = new();
        BlockSyntax block = (BlockSyntax)section.Statements[0];

        await Assert.That(baselines.GetBaseline(section))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(section.Labels[1]))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(block))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(block.Statements[0]))
            .IsEqualTo(5u);

        await Assert
            .That(baselines.GetBaseline(block.CloseBraceToken))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(section.Statements[1]))
            .IsEqualTo(4u);
    }
}

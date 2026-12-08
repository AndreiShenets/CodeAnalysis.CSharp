using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Parameter;

public class BaselineTests
{
    [Test]
    public async Task GetIndentCount_for_separated_parts_uses_parameter_continuation_and_inline_parts_inherit()
    {
        ParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<ParameterListSyntax>(
                """
                static class C
                {
                    static void M(
                        [System.Runtime.InteropServices.In]
                this
                in
                int
                value
                = 1,
                        ref int other
                    ) { }
                }
                """
            );

        StructuralBaselines baselines = new();

        ParameterSyntax separated = list.Parameters[0];
        ParameterSyntax inline = list.Parameters[1];

        await Assert.That(baselines.GetBaseline(separated))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(separated.AttributeLists[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(separated.Modifiers[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(separated.Modifiers[1]))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(separated.Type))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(separated.Identifier))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(separated.Default))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(inline.Type))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(inline.Identifier))
            .IsEqualTo(2u);
    }
}

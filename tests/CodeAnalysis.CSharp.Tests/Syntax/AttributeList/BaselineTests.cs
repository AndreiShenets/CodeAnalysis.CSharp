using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AttributeList;

public class BaselineTests
{
    [Test]
    public async Task GetIndentCount_for_detached_target_uses_two_entry_levels_and_host_closer()
    {
        AttributeListSyntax list =
            CSharpSyntaxTree.ParseFirst<AttributeListSyntax>(
                """
                [
                assembly: System.CLSCompliant(true)
                , System.Reflection.AssemblyTitle("")
                ]
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(list))
            .IsEqualTo(0u);

        await Assert
            .That(baselines.GetBaseline(list.OpenBracketToken))
            .IsEqualTo(0u);

        await Assert.That(baselines.GetBaseline(list.Target))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(list.Target!.Identifier))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(list.Attributes[0]))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(list.Attributes[1]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(list.Attributes.GetSeparator(0)))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(list.CloseBracketToken))
            .IsEqualTo(0u);
    }

    [Test]
    public async Task GetIndentCount_for_root_attribute_interiors_uses_root_baseline()
    {
        CompilationUnitSyntax root =
            CSharpSyntaxTree
                .ParseText(
                    """
                    [assembly: System.CLSCompliant(true)]
                    [module: System.Security.UnverifiableCode]
                    class C { }
                    """
                )
                .GetCompilationUnitRoot();

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(root.AttributeLists[0].Target))
            .IsEqualTo(0u);

        await Assert
            .That(baselines.GetBaseline(root.AttributeLists[0].Attributes[0]))
            .IsEqualTo(0u);

        await Assert
            .That(baselines.GetBaseline(root.AttributeLists[0].CloseBracketToken))
            .IsEqualTo(0u);

        await Assert
            .That(baselines.GetBaseline(root.AttributeLists[1].Target))
            .IsEqualTo(0u);

        await Assert
            .That(baselines.GetBaseline(root.AttributeLists[1].Attributes[0]))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(root.AttributeLists[1].CloseBracketToken))
            .IsEqualTo(0u);
    }
}

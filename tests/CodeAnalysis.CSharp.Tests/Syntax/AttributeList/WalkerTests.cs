using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AttributeList;

public class WalkerTests
{
    [Test]
    public async Task UpdateKey_recalculates_attributed_entry_and_header_baselines_after_containing_list_movement()
    {
        ParameterListSyntax list =
            CSharpSyntaxTree.ParseFirst<ParameterListSyntax>(
                """
                class C
                {
                    void M([System.Runtime.InteropServices.In]
                [System.Runtime.InteropServices.Out]
                ref int value) { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        ParameterSyntax original = list.Parameters[0];

        await Assert.That(walker.GetIndentCount(original.AttributeLists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(original.AttributeLists[1])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(original.Modifiers[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(original.Type)).IsEqualTo(1u);

        ParameterListSyntax replacement =
            list.WithOpenParenToken(list.OpenParenToken.WithTrailingTrivia(SyntaxFactory.LineFeed));

        walker.UpdateKey(list, replacement);

        ParameterSyntax parameter = replacement.Parameters[0];
        AttributeListSyntax attribute = parameter.AttributeLists[0];

        await Assert.That(walker.GetIndentCount(parameter)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(attribute)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(parameter.AttributeLists[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(attribute.Attributes[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(attribute.CloseBracketToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(parameter.Modifiers[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(parameter.Type)).IsEqualTo(2u);
    }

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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(list)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(list.OpenBracketToken)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(list.Target)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(list.Target!.Identifier)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(list.Attributes[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.Attributes[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.Attributes.GetSeparator(0))).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(list.CloseBracketToken)).IsEqualTo(0u);
        await Assert.That(walker.GetLeadingTriviaIndentCount(list.CloseBracketToken)).IsEqualTo(0u);
    }

    [Test]
    public async Task GetIndentCount_for_root_attribute_interiors_uses_root_baseline()
    {
        CompilationUnitSyntax root =
            CSharpSyntaxTree.ParseText(
                """
                [assembly: System.CLSCompliant(true)]
                [module: System.Security.UnverifiableCode]
                class C { }
                """
            ).GetCompilationUnitRoot();

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        foreach (AttributeListSyntax list in root.AttributeLists)
        {
            await Assert.That(walker.GetIndentCount(list.Target)).IsEqualTo(0u);
            await Assert.That(walker.GetIndentCount(list.Attributes[0])).IsEqualTo(1u);
            await Assert.That(walker.GetIndentCount(list.CloseBracketToken)).IsEqualTo(0u);
        }
    }

    [Test]
    public async Task UpdateKey_preserves_list_context_and_detached_target_offsets()
    {
        AttributeListSyntax list =
            CSharpSyntaxTree.ParseFirst<AttributeListSyntax>(
                """
                [
                    assembly: System.CLSCompliant(true)
                ]
                """
            );

        AttributeListSyntax replacement =
            list.WithCloseBracketToken(list.CloseBracketToken.WithLeadingTrivia(SyntaxFactory.Whitespace("    ")));

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        walker.UpdateKey(list, replacement);

        await Assert.That(walker.GetIndentCount(replacement)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(replacement.Target)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(replacement.Attributes[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.CloseBracketToken)).IsEqualTo(0u);
    }
}

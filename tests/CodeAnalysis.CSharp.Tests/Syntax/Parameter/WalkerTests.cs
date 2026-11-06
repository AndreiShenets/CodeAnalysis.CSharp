using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Parameter;

public class WalkerTests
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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        ParameterSyntax separated = list.Parameters[0];
        ParameterSyntax inline = list.Parameters[1];

        await Assert.That(walker.GetIndentCount(separated)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(separated.AttributeLists[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(separated.Modifiers[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(separated.Modifiers[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(separated.Type)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(separated.Identifier)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(separated.Default)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(inline.Type)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(inline.Identifier)).IsEqualTo(2u);
    }
}

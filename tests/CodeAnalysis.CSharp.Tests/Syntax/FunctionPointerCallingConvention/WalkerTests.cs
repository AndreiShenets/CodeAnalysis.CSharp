using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FunctionPointerCallingConvention;

public class WalkerTests
{
    [Test]
    public async Task GetIndentCount_for_guarded_list_uses_convention_baseline_plus_one()
    {
        FunctionPointerCallingConventionSyntax[] conventions =
            CSharpSyntaxTree.ParseText(
                    """
                    unsafe class C
                    {
                        delegate* unmanaged[Cdecl]<int, void> attached;

                        delegate* unmanaged // keep
                    [Cdecl]<int, void> guarded;
                    }
                    """
                )
                .GetRoot()
                .DescendantNodes()
                .OfType<FunctionPointerCallingConventionSyntax>()
                .ToArray();

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(conventions[0].UnmanagedCallingConventionList)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(conventions[1].UnmanagedCallingConventionList)).IsEqualTo(2u);
    }
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.BaseList;

public class DiscoveryTests
{
    [Test]
    public async Task Supported_base_list_and_primary_entry_are_nearest_owners()
    {
        BaseListSyntax list =
            CSharpSyntaxTree.ParseFirst<BaseListSyntax>(
                """
                class B(int value) { }
                class C() : B(1), System.IDisposable
                {
                    public void Dispose() { }
                }
                """
            );

        PrimaryConstructorBaseTypeSyntax primary = (PrimaryConstructorBaseTypeSyntax)list.Types[0];

        await Assert.That(SyntaxKind.BaseList.IsSupportedKind()).IsTrue();
        await Assert.That(SyntaxKind.PrimaryConstructorBaseType.IsSupportedKind()).IsTrue();
        await Assert.That(list.IsSupportedNode()).IsTrue();
        await Assert.That(primary.IsSupportedNode()).IsTrue();
        await Assert.That(primary.Type.FindNearestSupportedAncestor()).IsEqualTo(primary);
        await Assert.That(list.Types[1].FindNearestSupportedAncestor()).IsEqualTo(list);
    }
}

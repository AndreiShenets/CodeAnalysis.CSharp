using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests;

public class Tests
{
    [Test]
    public async Task GetIndentCount_returns_zero_for_RootNode()
    {
        SyntaxNode root = SyntaxFactory.CompilationUnit();
        StructuralHonestyIndentationWalker walker = new(root, CancellationToken.None);

        uint indentCount = walker.GetIndentCount(root);

        await Assert.That(indentCount).IsEqualTo(0u);
    }
}

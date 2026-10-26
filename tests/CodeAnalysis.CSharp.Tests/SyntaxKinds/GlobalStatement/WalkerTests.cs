using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.GlobalStatement;

public class WalkerTests
{
    [Test]
    public async Task GetIndentCount_passes_root_baseline_through_wrapper_to_statement()
    {
        CompilationUnitSyntax root =
            SyntaxFactory.ParseCompilationUnit(
                """
                        System.Console.WriteLine(1);
                """
            );

        GlobalStatementSyntax wrapper = (GlobalStatementSyntax)root.Members[0];
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(root)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(wrapper)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(wrapper.Statement)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(wrapper.Statement.GetFirstToken())).IsEqualTo(0u);
    }
}

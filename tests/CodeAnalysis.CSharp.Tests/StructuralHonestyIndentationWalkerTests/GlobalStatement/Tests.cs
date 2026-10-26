using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.GlobalStatement;

public class Tests
{
    [Test]
    [TestArea(
        typeof(GlobalStatementSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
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

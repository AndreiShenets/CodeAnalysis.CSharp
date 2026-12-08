using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.GlobalStatement;

public class BaselineTests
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
        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(root))
            .IsEqualTo(0u);

        await Assert.That(baselines.GetBaseline(wrapper))
            .IsEqualTo(0u);

        await Assert.That(baselines.GetBaseline(wrapper.Statement))
            .IsEqualTo(0u);

        await Assert
            .That(baselines.GetBaseline(wrapper.Statement.GetFirstToken()))
            .IsEqualTo(0u);
    }
}

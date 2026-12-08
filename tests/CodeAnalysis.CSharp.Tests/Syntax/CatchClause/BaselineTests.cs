using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CatchClause;

public class BaselineTests
{
    [Test]
    public async Task Guarded_declaration_and_separated_filter_add_one_level_and_block_uses_catch_baseline()
    {
        CatchClauseSyntax catchClause =
            CSharpSyntaxTree.ParseFirst<CatchClauseSyntax>(
                """
                class C
                {
                    void M()
                    {
                        try
                        { }
                        catch // keep
                            (
                                System.Exception e
                            )
                            when (e.Data != null)
                        { }
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(catchClause))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(catchClause.Declaration))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(catchClause.Filter))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(catchClause.Block))
            .IsEqualTo(2u);
    }
}

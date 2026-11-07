using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CatchClause;

public class WalkerTests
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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(catchClause)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(catchClause.Declaration)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(catchClause.Filter)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(catchClause.Block)).IsEqualTo(2u);
    }
}

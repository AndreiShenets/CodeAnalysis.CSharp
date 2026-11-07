using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TryStatement;

public class WalkerTests
{
    [Test]
    public async Task Try_block_and_separated_clauses_use_try_baseline()
    {
        TryStatementSyntax statement =
            CSharpSyntaxTree.ParseFirst<TryStatementSyntax>(
                """
                class C
                {
                    void M()
                    {
                        try
                        {
                        }
                        catch
                        {
                            M();
                        }
                        finally
                        {
                        }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        CatchClauseSyntax catchClause = statement.Catches[0];
        FinallyClauseSyntax finallyClause = statement.Finally!;

        await Assert.That(walker.GetIndentCount(statement)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.Block)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(catchClause)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(catchClause.Block)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(catchClause.Block.Statements[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(finallyClause)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(finallyClause.Block)).IsEqualTo(2u);
    }
}

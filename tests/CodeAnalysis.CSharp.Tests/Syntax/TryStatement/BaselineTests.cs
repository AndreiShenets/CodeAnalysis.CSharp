using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TryStatement;

public class BaselineTests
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

        StructuralBaselines baselines = new();
        CatchClauseSyntax catchClause = statement.Catches[0];
        FinallyClauseSyntax finallyClause = statement.Finally!;

        await Assert.That(baselines.GetBaseline(statement))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(statement.Block))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(catchClause))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(catchClause.Block))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(catchClause.Block.Statements[0]))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(finallyClause))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(finallyClause.Block))
            .IsEqualTo(2u);
    }
}

using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ReturnStatement;

public class WalkerTests
{
    [Test]
    public async Task Separated_value_uses_baseline_plus_one_and_guarded_terminator_uses_statement_baseline()
    {
        ReturnStatementSyntax statement =
            CSharpSyntaxTree.ParseFirst<ReturnStatementSyntax>(
                """
                class C
                {
                    int M()
                    {
                        return
                            1 // keep
                                ;
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(statement)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.Expression)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.SemicolonToken)).IsEqualTo(2u);
    }

    [Test]
    public async Task Inline_value_inherits_statement_baseline()
    {
        ReturnStatementSyntax statement =
            CSharpSyntaxTree.ParseFirst<ReturnStatementSyntax>(
                """
                class C
                {
                    async System.Threading.Tasks.Task<int> M(System.Threading.Tasks.Task<int> t)
                    {
                        return await t;
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(statement.Expression)).IsEqualTo(2u);
    }
}

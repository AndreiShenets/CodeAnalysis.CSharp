using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ThrowStatement;

public class WalkerTests
{
    [Test]
    public async Task Separated_value_uses_baseline_plus_one_and_guarded_terminator_uses_statement_baseline()
    {
        ThrowStatementSyntax statement =
            CSharpSyntaxTree.ParseFirst<ThrowStatementSyntax>(
                """
                class C
                {
                    void M()
                    {
                        throw
                            new System.InvalidOperationException() // keep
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
}

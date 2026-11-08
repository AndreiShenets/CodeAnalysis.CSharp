using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExpressionStatement;

public class WalkerTests
{
    [Test]
    public async Task Expression_and_guarded_terminator_inherit_statement_baseline()
    {
        ExpressionStatementSyntax statement =
            CSharpSyntaxTree.ParseFirst<ExpressionStatementSyntax>(
                """
                class C
                {
                    void M()
                    {
                        System.Console.WriteLine() // keep
                                ;
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(statement)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.Expression)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.SemicolonToken)).IsEqualTo(2u);
        await Assert.That(walker.GetLeadingTriviaIndentCount(statement.SemicolonToken)).IsEqualTo(2u);
    }
}

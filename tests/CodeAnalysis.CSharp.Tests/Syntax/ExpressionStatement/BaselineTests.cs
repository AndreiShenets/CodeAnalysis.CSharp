using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExpressionStatement;

public class BaselineTests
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(statement)).IsEqualTo(2u);
        await Assert.That(baselines.GetBaseline(statement.Expression)).IsEqualTo(2u);
        await Assert.That(baselines.GetBaseline(statement.SemicolonToken)).IsEqualTo(2u);
        await Assert.That(baselines.GetLeadingTriviaBaseline(statement.SemicolonToken)).IsEqualTo(2u);
    }
}

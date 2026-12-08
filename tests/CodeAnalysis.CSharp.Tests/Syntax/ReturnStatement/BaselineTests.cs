using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ReturnStatement;

public class BaselineTests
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(statement))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(statement.Expression))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(statement.SemicolonToken))
            .IsEqualTo(2u);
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(statement.Expression))
            .IsEqualTo(2u);
    }
}

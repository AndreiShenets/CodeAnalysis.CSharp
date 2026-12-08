using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ThrowStatement;

public class BaselineTests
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(statement))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(statement.Expression))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(statement.SemicolonToken))
            .IsEqualTo(2u);
    }
}

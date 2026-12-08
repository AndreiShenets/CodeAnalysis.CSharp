using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.WhileStatement;

public class BaselineTests
{
    [Test]
    public async Task Separated_condition_close_paren_and_bodies_use_while_relative_levels()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M(bool a)
                    {
                        while (
                            a
                        )
                            continue;

                        while (a)
                        {
                            continue;
                        }
                    }
                }
                """
            );

        StructuralBaselines baselines = new();
        WhileStatementSyntax statement = (WhileStatementSyntax)method.Body!.Statements[0];
        WhileStatementSyntax braced = (WhileStatementSyntax)method.Body!.Statements[1];
        BlockSyntax body = (BlockSyntax)braced.Statement;

        await Assert.That(baselines.GetBaseline(statement))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(statement.Condition))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(statement.CloseParenToken))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(statement.Statement))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(body))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(body.Statements[0]))
            .IsEqualTo(3u);
    }

    [Test]
    public async Task Guarded_parens_use_while_baseline_plus_one_around_separated_condition()
    {
        WhileStatementSyntax statement =
            CSharpSyntaxTree.ParseFirst<WhileStatementSyntax>(
                """
                class C
                {
                    void M(bool a, bool b)
                    {
                        while // keep
                            (
                                a
                                && b
                            )
                            continue;
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(statement.OpenParenToken))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(statement.Condition))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(statement.CloseParenToken))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(statement.Statement))
            .IsEqualTo(3u);
    }
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.IfStatement;

public class BaselineTests
{
    [Test]
    public async Task Separated_condition_close_paren_bodies_and_else_use_if_relative_levels()
    {
        IfStatementSyntax statement =
            CSharpSyntaxTree.ParseFirst<IfStatementSyntax>(
                """
                class C
                {
                    void M(bool a)
                    {
                        if (
                            a
                        )
                            return;
                        else
                            return;
                    }
                }
                """
            );

        StructuralBaselines baselines = new();
        ElseClauseSyntax elseClause = statement.Else!;

        await Assert.That(baselines.GetBaseline(statement))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(statement.Condition))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(statement.CloseParenToken))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(statement.Statement))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(elseClause))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(elseClause.Statement))
            .IsEqualTo(3u);
    }

    [Test]
    public async Task Guarded_parens_use_if_baseline_plus_one_around_separated_condition()
    {
        IfStatementSyntax statement =
            CSharpSyntaxTree.ParseFirst<IfStatementSyntax>(
                """
                class C
                {
                    void M(bool a, bool b)
                    {
                        if // keep
                            (
                                a
                                && b
                            )
                            return;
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

    [Test]
    public async Task Multiline_if_and_else_if_conditions_close_at_the_first_if_baseline()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M(bool a, bool b)
                    {
                        if (a
                            && b
                        )
                            return;
                        else if (
                            a
                            && b
                        )
                            return;
                    }
                }
                """
            );

        StructuralBaselines baselines = new();
        IfStatementSyntax statement = (IfStatementSyntax)method.Body!.Statements[0];
        IfStatementSyntax nested = (IfStatementSyntax)statement.Else!.Statement;

        await Assert.That(baselines.GetBaseline(statement.Condition))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(statement.CloseParenToken))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(statement.Statement))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(nested.Condition))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(nested.CloseParenToken))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(nested.Statement))
            .IsEqualTo(3u);
    }

    [Test]
    public async Task Else_if_chain_links_share_the_first_if_baseline()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M(bool a)
                    {
                        if (a)
                        {
                        }
                        else if (a)
                        {
                            return;
                        }
                        else
                            return;
                    }
                }
                """
            );

        StructuralBaselines baselines = new();
        IfStatementSyntax statement = (IfStatementSyntax)method.Body!.Statements[0];
        IfStatementSyntax nested = (IfStatementSyntax)statement.Else!.Statement;
        BlockSyntax nestedBody = (BlockSyntax)nested.Statement;

        await Assert.That(baselines.GetBaseline(statement.Else))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(nested))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(nestedBody))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(nestedBody.Statements[0]))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(nested.Else!))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(nested.Else!.Statement))
            .IsEqualTo(3u);
    }
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.UsingStatement;

public class BaselineTests
{
    [Test]
    public async Task Separated_expression_or_declaration_close_paren_and_bodies_use_using_relative_levels()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M(System.IDisposable a)
                    {
                        using (
                            a
                        )
                            a.Dispose();

                        using (a)
                        {
                            a.Dispose();
                        }

                        using (
                            var x = a
                        )
                            x.Dispose();
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        UsingStatementSyntax statement =
            (UsingStatementSyntax)method.Body
                !.Statements[0];

        UsingStatementSyntax braced =
            (UsingStatementSyntax)method.Body
                !.Statements[1];

        UsingStatementSyntax declared =
            (UsingStatementSyntax)method.Body
                !.Statements[2];

        BlockSyntax body = (BlockSyntax)braced.Statement;

        await Assert.That(baselines.GetBaseline(statement)).IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(statement.Expression!))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(statement.CloseParenToken))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(statement.Statement)).IsEqualTo(3u);
        await Assert.That(baselines.GetBaseline(body)).IsEqualTo(2u);
        await Assert.That(baselines.GetBaseline(body.Statements[0])).IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(declared.Declaration!))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(declared.CloseParenToken))
            .IsEqualTo(2u);
    }

    [Test]
    public async Task Stacked_using_bodies_share_the_outer_using_baseline()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M(System.IDisposable a, System.IDisposable b)
                    {
                        using (var x = a)
                        using (b)
                            x.Dispose();
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        UsingStatementSyntax outer =
            (UsingStatementSyntax)method.Body
                !.Statements[0];

        UsingStatementSyntax inner = (UsingStatementSyntax)outer.Statement;

        await Assert.That(baselines.GetBaseline(outer)).IsEqualTo(2u);
        await Assert.That(baselines.GetBaseline(inner)).IsEqualTo(2u);
        await Assert.That(baselines.GetBaseline(inner.Statement)).IsEqualTo(3u);
    }

    [Test]
    public async Task Guarded_open_paren_and_guarded_using_use_statement_baseline_plus_one_parentheses()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    async System.Threading.Tasks.Task M(System.IAsyncDisposable c)
                    {
                        using // keep
                            (
                                var x = c as System.IDisposable
                            )
                            return;

                        await // keep
                            using (
                                var y = c
                            )
                            return;
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        UsingStatementSyntax guardedParen =
            (UsingStatementSyntax)method.Body
                !.Statements[0];

        UsingStatementSyntax guardedUsing =
            (UsingStatementSyntax)method.Body
                !.Statements[1];

        await Assert
            .That(baselines.GetBaseline(guardedParen.OpenParenToken))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(guardedParen.Declaration!))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(guardedParen.CloseParenToken))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(guardedParen.Statement))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(guardedUsing.UsingKeyword))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(guardedUsing.Declaration!))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(guardedUsing.CloseParenToken))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(guardedUsing.Statement))
            .IsEqualTo(3u);
    }
}

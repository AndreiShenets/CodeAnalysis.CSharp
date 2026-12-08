using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.LockStatement;

public class BaselineTests
{
    [Test]
    public async Task Separated_expression_close_paren_and_bodies_use_lock_relative_levels()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M(object a)
                    {
                        lock (
                            a
                        )
                            M(a);

                        lock (a)
                        {
                            M(a);
                        }
                    }
                }
                """
            );

        StructuralBaselines baselines = new();
        LockStatementSyntax statement = (LockStatementSyntax)method.Body!.Statements[0];
        LockStatementSyntax braced = (LockStatementSyntax)method.Body!.Statements[1];
        BlockSyntax body = (BlockSyntax)braced.Statement;

        await Assert.That(baselines.GetBaseline(statement))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(statement.Expression))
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
    public async Task Stacked_lock_bodies_share_the_outer_lock_baseline()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M(object a, object b)
                    {
                        lock (a)
                        lock (b)
                            M(a, b);
                    }
                }
                """
            );

        StructuralBaselines baselines = new();
        LockStatementSyntax outer = (LockStatementSyntax)method.Body!.Statements[0];
        LockStatementSyntax inner = (LockStatementSyntax)outer.Statement;

        await Assert.That(baselines.GetBaseline(outer))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(inner))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(inner.Statement))
            .IsEqualTo(3u);
    }

    [Test]
    public async Task Guarded_open_paren_uses_statement_baseline_plus_one_parentheses()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M(object a)
                    {
                        lock // keep
                            (
                                a
                            )
                            M(a);
                    }
                }
                """
            );

        StructuralBaselines baselines = new();
        LockStatementSyntax statement = (LockStatementSyntax)method.Body!.Statements[0];

        await Assert
            .That(baselines.GetBaseline(statement.OpenParenToken))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(statement.Expression))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(statement.CloseParenToken))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(statement.Statement))
            .IsEqualTo(3u);
    }
}

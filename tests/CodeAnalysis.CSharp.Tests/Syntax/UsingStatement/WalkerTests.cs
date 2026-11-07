using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.UsingStatement;

public class WalkerTests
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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        UsingStatementSyntax statement = (UsingStatementSyntax)method.Body!.Statements[0];
        UsingStatementSyntax braced = (UsingStatementSyntax)method.Body!.Statements[1];
        UsingStatementSyntax declared = (UsingStatementSyntax)method.Body!.Statements[2];
        BlockSyntax body = (BlockSyntax)braced.Statement;

        await Assert.That(walker.GetIndentCount(statement)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.Expression!)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.CloseParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.Statement)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(body)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(body.Statements[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(declared.Declaration!)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(declared.CloseParenToken)).IsEqualTo(2u);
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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        UsingStatementSyntax outer = (UsingStatementSyntax)method.Body!.Statements[0];
        UsingStatementSyntax inner = (UsingStatementSyntax)outer.Statement;

        await Assert.That(walker.GetIndentCount(outer)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(inner)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(inner.Statement)).IsEqualTo(3u);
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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        UsingStatementSyntax guardedParen = (UsingStatementSyntax)method.Body!.Statements[0];
        UsingStatementSyntax guardedUsing = (UsingStatementSyntax)method.Body!.Statements[1];

        await Assert.That(walker.GetIndentCount(guardedParen.OpenParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(guardedParen.Declaration!)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(guardedParen.CloseParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(guardedParen.Statement)).IsEqualTo(3u);

        await Assert.That(walker.GetIndentCount(guardedUsing.UsingKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(guardedUsing.Declaration!)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(guardedUsing.CloseParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(guardedUsing.Statement)).IsEqualTo(3u);
    }
}

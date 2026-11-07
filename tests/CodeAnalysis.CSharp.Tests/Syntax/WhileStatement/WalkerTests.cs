using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.WhileStatement;

public class WalkerTests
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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        WhileStatementSyntax statement = (WhileStatementSyntax)method.Body!.Statements[0];
        WhileStatementSyntax braced = (WhileStatementSyntax)method.Body!.Statements[1];
        BlockSyntax body = (BlockSyntax)braced.Statement;

        await Assert.That(walker.GetIndentCount(statement)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.Condition)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.CloseParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.Statement)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(body)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(body.Statements[0])).IsEqualTo(3u);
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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(statement.OpenParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.Condition)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(statement.CloseParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.Statement)).IsEqualTo(3u);
    }
}

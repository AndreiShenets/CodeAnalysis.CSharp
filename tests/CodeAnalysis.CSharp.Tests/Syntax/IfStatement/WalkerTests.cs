using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.IfStatement;

public class WalkerTests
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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        ElseClauseSyntax elseClause = statement.Else!;

        await Assert.That(walker.GetIndentCount(statement)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.Condition)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.CloseParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.Statement)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(elseClause)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(elseClause.Statement)).IsEqualTo(3u);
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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(statement.OpenParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.Condition)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(statement.CloseParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.Statement)).IsEqualTo(3u);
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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        IfStatementSyntax statement = (IfStatementSyntax)method.Body!.Statements[0];
        IfStatementSyntax nested = (IfStatementSyntax)statement.Else!.Statement;

        await Assert.That(walker.GetIndentCount(statement.Condition)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.CloseParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.Statement)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(nested.Condition)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(nested.CloseParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(nested.Statement)).IsEqualTo(3u);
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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        IfStatementSyntax statement = (IfStatementSyntax)method.Body!.Statements[0];
        IfStatementSyntax nested = (IfStatementSyntax)statement.Else!.Statement;
        BlockSyntax nestedBody = (BlockSyntax)nested.Statement;

        await Assert.That(walker.GetIndentCount(statement.Else)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(nested)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(nestedBody)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(nestedBody.Statements[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(nested.Else!)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(nested.Else!.Statement)).IsEqualTo(3u);
    }
}

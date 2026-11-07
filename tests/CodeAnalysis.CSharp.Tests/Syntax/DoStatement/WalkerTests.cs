using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.DoStatement;

public class WalkerTests
{
    [Test]
    public async Task Bodies_trailing_while_separated_condition_and_close_paren_use_do_relative_levels()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M(bool a)
                    {
                        do
                            continue;
                        while (
                            a
                        );

                        do
                        {
                            continue;
                        }
                        while (a);
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        DoStatementSyntax statement = (DoStatementSyntax)method.Body!.Statements[0];
        DoStatementSyntax braced = (DoStatementSyntax)method.Body!.Statements[1];
        BlockSyntax body = (BlockSyntax)braced.Statement;

        await Assert.That(walker.GetIndentCount(statement)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.Statement)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.WhileKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.Condition)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.CloseParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(body)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(body.Statements[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(braced.WhileKeyword)).IsEqualTo(2u);
    }

    [Test]
    public async Task Guarded_parens_use_do_baseline_plus_one_and_guarded_semicolon_uses_do_baseline()
    {
        DoStatementSyntax statement =
            CSharpSyntaxTree.ParseFirst<DoStatementSyntax>(
                """
                class C
                {
                    void M(bool a, bool b)
                    {
                        do
                            continue;
                        while // keep
                            (
                                a
                                && b
                            ) // keep
                        ;
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(statement.OpenParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.Condition)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(statement.CloseParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.SemicolonToken)).IsEqualTo(2u);
    }
}

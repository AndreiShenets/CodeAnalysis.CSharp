using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ForEachStatement;

public class WalkerTests
{
    [Test]
    public async Task Expanded_header_parts_close_paren_and_bodies_use_foreach_relative_levels()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M(int[] values)
                    {
                        foreach (
                            int // keep
                                item
                            in values
                        )
                            continue;

                        foreach (var item in values)
                        {
                            continue;
                        }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        ForEachStatementSyntax statement = (ForEachStatementSyntax)method.Body!.Statements[0];
        ForEachStatementSyntax braced = (ForEachStatementSyntax)method.Body!.Statements[1];
        BlockSyntax body = (BlockSyntax)braced.Statement;

        await Assert.That(walker.GetIndentCount(statement)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.Type)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.Identifier)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(statement.InKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.CloseParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.Statement)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(body)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(body.Statements[0])).IsEqualTo(3u);
    }

    [Test]
    public async Task Guarded_open_paren_and_guarded_foreach_use_statement_baseline_plus_one_parentheses()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    async System.Threading.Tasks.Task M(System.Collections.Generic.IAsyncEnumerable<int> rows)
                    {
                        foreach // keep
                            (
                                var item
                                in new[] { 0 }
                            )
                            continue;

                        await // keep
                            foreach (
                                var row
                                in rows
                            )
                            continue;
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        ForEachStatementSyntax guardedParen = (ForEachStatementSyntax)method.Body!.Statements[0];
        ForEachStatementSyntax guardedForEach = (ForEachStatementSyntax)method.Body!.Statements[1];

        await Assert.That(walker.GetIndentCount(guardedParen.OpenParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(guardedParen.Type)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(guardedParen.InKeyword)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(guardedParen.CloseParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(guardedParen.Statement)).IsEqualTo(3u);

        await Assert.That(walker.GetIndentCount(guardedForEach.ForEachKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(guardedForEach.Type)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(guardedForEach.InKeyword)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(guardedForEach.CloseParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(guardedForEach.Statement)).IsEqualTo(3u);
    }
}

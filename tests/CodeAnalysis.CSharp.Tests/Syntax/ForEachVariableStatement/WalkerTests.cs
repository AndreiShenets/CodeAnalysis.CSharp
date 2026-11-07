using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ForEachVariableStatement;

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
                    void M((int, string)[] pairs)
                    {
                        foreach (
                            var (key, value)
                            in pairs
                        )
                            continue;

                        foreach ((var id, _) in pairs)
                        {
                            continue;
                        }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        ForEachVariableStatementSyntax statement = (ForEachVariableStatementSyntax)method.Body!.Statements[0];
        ForEachVariableStatementSyntax braced = (ForEachVariableStatementSyntax)method.Body!.Statements[1];
        BlockSyntax body = (BlockSyntax)braced.Statement;

        await Assert.That(walker.GetIndentCount(statement)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.Variable)).IsEqualTo(3u);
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
                    async System.Threading.Tasks.Task M(System.Collections.Generic.IAsyncEnumerable<(int, string)> rows)
                    {
                        foreach // keep
                            (
                                var (key, value)
                                in new[] { (0, "a") }
                            )
                            continue;

                        await // keep
                            foreach (
                                (var id, _)
                                in rows
                            )
                            continue;
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        ForEachVariableStatementSyntax guardedParen = (ForEachVariableStatementSyntax)method.Body!.Statements[0];
        ForEachVariableStatementSyntax guardedForEach = (ForEachVariableStatementSyntax)method.Body!.Statements[1];

        await Assert.That(walker.GetIndentCount(guardedParen.OpenParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(guardedParen.Variable)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(guardedParen.InKeyword)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(guardedParen.CloseParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(guardedParen.Statement)).IsEqualTo(3u);

        await Assert.That(walker.GetIndentCount(guardedForEach.ForEachKeyword)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(guardedForEach.Variable)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(guardedForEach.InKeyword)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(guardedForEach.CloseParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(guardedForEach.Statement)).IsEqualTo(3u);
    }
}

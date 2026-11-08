using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FixedStatement;

public class WalkerTests
{
    [Test]
    public async Task Separated_declaration_close_paren_and_bodies_use_fixed_relative_levels()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    unsafe void M(int[] a)
                    {
                        fixed (
                            int* p = a
                        )
                            *p = 0;

                        fixed (int* p = a)
                        {
                            *p = 0;
                        }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        FixedStatementSyntax statement = (FixedStatementSyntax)method.Body!.Statements[0];
        FixedStatementSyntax braced = (FixedStatementSyntax)method.Body!.Statements[1];
        BlockSyntax body = (BlockSyntax)braced.Statement;

        await Assert.That(walker.GetIndentCount(statement)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.Declaration)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.CloseParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(statement.Statement)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(body)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(body.Statements[0])).IsEqualTo(3u);
    }

    [Test]
    public async Task Stacked_fixed_bodies_share_the_outer_fixed_baseline()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    unsafe void M(int[] a, int[] b)
                    {
                        fixed (int* p = a)
                        fixed (int* q = b)
                            *p = *q;
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        FixedStatementSyntax outer = (FixedStatementSyntax)method.Body!.Statements[0];
        FixedStatementSyntax inner = (FixedStatementSyntax)outer.Statement;

        await Assert.That(walker.GetIndentCount(outer)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(inner)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(inner.Statement)).IsEqualTo(3u);
    }

    [Test]
    public async Task Guarded_open_paren_uses_statement_baseline_plus_one_parentheses()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    unsafe void M(int[] a)
                    {
                        fixed // keep
                            (
                                int* p = a
                            )
                            *p = 0;
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        FixedStatementSyntax statement = (FixedStatementSyntax)method.Body!.Statements[0];

        await Assert.That(walker.GetIndentCount(statement.OpenParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.Declaration)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(statement.CloseParenToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(statement.Statement)).IsEqualTo(3u);
    }
}

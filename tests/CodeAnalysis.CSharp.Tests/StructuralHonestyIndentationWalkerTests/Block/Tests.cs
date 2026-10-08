using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.Block;

public class Tests
{
    [Test]
    public async Task Nested_constructor_block_statements_and_comments_share_structural_levels()
    {
        ConstructorDeclarationSyntax constructor =
            CSharpSyntaxTree.ParseFirst<ConstructorDeclarationSyntax>(
                """
                class C
                {
                    class Nested
                    {
                        public
                            Nested() { { ; } }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        BlockSyntax body = constructor.Body!;
        BlockSyntax nested = (BlockSyntax)body.Statements[0];

        await Assert.That(walker.GetIndentCount(body)).IsEqualTo(2u);
        await Assert.That(walker.GetBlockInteriorIndentCount(body)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(nested)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(nested.Statements[0])).IsEqualTo(4u);
        await Assert.That(walker.GetBlockInteriorIndentCount(nested)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(nested.CloseBraceToken)).IsEqualTo(3u);
    }

    [Test]
    public async Task Detached_nested_replacement_retains_descendant_statement_and_comment_baselines()
    {
        ConstructorDeclarationSyntax constructor =
            CSharpSyntaxTree.ParseFirst<ConstructorDeclarationSyntax>(
                """
                class C
                {
                    C() { if (true) { { ; } } }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        BlockSyntax body = (BlockSyntax)((IfStatementSyntax)constructor.Body!.Statements[0]).Statement;
        BlockSyntax replacement = body.WithOpenBraceToken(body.OpenBraceToken.WithTrailingTrivia(SyntaxFactory.LineFeed));
        walker.UpdateKey(body, replacement);
        BlockSyntax nested = (BlockSyntax)replacement.Statements[0];

        await Assert.That(walker.GetIndentCount(replacement)).IsEqualTo(2u);
        await Assert.That(walker.GetBlockInteriorIndentCount(replacement)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(nested)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(nested.Statements[0].GetFirstToken())).IsEqualTo(4u);
        await Assert.That(walker.GetBlockInteriorIndentCount(nested)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(nested.CloseBraceToken)).IsEqualTo(3u);
    }

    [Test]
    public async Task Direct_statement_starts_share_one_structural_level()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M() { label: ; [System.Obsolete] void Local() {} ; { ; } }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        BlockSyntax body = method.Body!;

        foreach (StatementSyntax statement in body.Statements)
        {
            await Assert.That(walker.GetIndentCount(statement)).IsEqualTo(2u);
            await Assert.That(walker.GetIndentCount(statement.GetFirstToken())).IsEqualTo(2u);
        }

        await Assert.That(walker.GetIndentCount(body.OpenBraceToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(body.CloseBraceToken)).IsEqualTo(1u);
    }

    [Test]
    public async Task Replacement_body_retains_direct_nested_block_level()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    public
                        void M() { { ; } }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        BlockSyntax body = method.Body!;
        BlockSyntax replacement = body.WithOpenBraceToken(body.OpenBraceToken.WithTrailingTrivia(SyntaxFactory.LineFeed));
        walker.UpdateKey(body, replacement);

        await Assert.That(walker.GetIndentCount(replacement.Statements[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.Statements[0].GetFirstToken())).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(replacement.CloseBraceToken)).IsEqualTo(1u);
    }
}

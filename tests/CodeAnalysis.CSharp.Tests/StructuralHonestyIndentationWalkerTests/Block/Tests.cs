using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.Block;

public class Tests
{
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

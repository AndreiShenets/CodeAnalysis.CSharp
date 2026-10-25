using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.Block;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public async Task Leading_comments_before_closing_delimiters_use_content_indentation()
    {
        MethodDeclarationSyntax method =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M(
                        int value
                        // End of parameters.
                    )
                    {
                        // End of body.
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        BlockSyntax body = method.Body!;

        await Assert.That(walker.GetLeadingTriviaIndentCount(body.CloseBraceToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(body.CloseBraceToken)).IsEqualTo(1u);
        await Assert.That(walker.GetLeadingTriviaIndentCount(method.ParameterList.CloseParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(method.ParameterList.CloseParenToken)).IsEqualTo(1u);
    }

    [Test]
    public async Task Leading_trivia_uses_code_baseline_for_other_nodes_and_delimiters()
    {
        ClassDeclarationSyntax declaration =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                class C
                {
                    void M(
                        int value
                    )
                    {
                        return;
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        MethodDeclarationSyntax method = (MethodDeclarationSyntax)declaration.Members[0];

        await Assert.That(walker.GetLeadingTriviaIndentCount(method)).IsEqualTo(1u);
        await Assert.That(walker.GetLeadingTriviaIndentCount(method.Body!.OpenBraceToken)).IsEqualTo(1u);
        await Assert.That(walker.GetLeadingTriviaIndentCount(method.Body.Statements[0].GetFirstToken())).IsEqualTo(2u);
    }

    [Test]
    public async Task Nested_constructor_blocks_and_statements_use_structural_levels()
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
        await Assert.That(walker.GetIndentCount(nested)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(nested.Statements[0])).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(nested.CloseBraceToken)).IsEqualTo(3u);
    }

    [Test]
    public async Task Detached_nested_replacement_retains_descendant_block_and_statement_baselines()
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
        await Assert.That(walker.GetIndentCount(nested)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(nested.Statements[0].GetFirstToken())).IsEqualTo(4u);
        await Assert.That(walker.GetLeadingTriviaIndentCount(nested.CloseBraceToken)).IsEqualTo(4u);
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

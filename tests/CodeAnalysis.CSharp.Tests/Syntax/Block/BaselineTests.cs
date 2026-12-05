using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Block;

public class BaselineTests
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

        StructuralBaselines baselines = new();
        BlockSyntax body = method.Body!;

        await Assert.That(baselines.GetLeadingTriviaBaseline(body.CloseBraceToken)).IsEqualTo(2u);
        await Assert.That(baselines.GetBaseline(body.CloseBraceToken)).IsEqualTo(1u);
        await Assert.That(baselines.GetLeadingTriviaBaseline(method.ParameterList.CloseParenToken)).IsEqualTo(2u);
        await Assert.That(baselines.GetBaseline(method.ParameterList.CloseParenToken)).IsEqualTo(1u);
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

        StructuralBaselines baselines = new();
        MethodDeclarationSyntax method = (MethodDeclarationSyntax)declaration.Members[0];

        await Assert.That(baselines.GetLeadingTriviaBaseline(method)).IsEqualTo(1u);
        await Assert.That(baselines.GetLeadingTriviaBaseline(method.Body!.OpenBraceToken)).IsEqualTo(1u);
        await Assert.That(baselines.GetLeadingTriviaBaseline(method.Body.Statements[0].GetFirstToken())).IsEqualTo(2u);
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

        StructuralBaselines baselines = new();
        BlockSyntax body = constructor.Body!;
        BlockSyntax nested = (BlockSyntax)body.Statements[0];

        await Assert.That(baselines.GetBaseline(body)).IsEqualTo(2u);
        await Assert.That(baselines.GetBaseline(nested)).IsEqualTo(3u);
        await Assert.That(baselines.GetBaseline(nested.Statements[0])).IsEqualTo(4u);
        await Assert.That(baselines.GetBaseline(nested.CloseBraceToken)).IsEqualTo(3u);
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

        StructuralBaselines baselines = new();
        BlockSyntax body = method.Body!;

        foreach (StatementSyntax statement in body.Statements)
        {
            await Assert.That(baselines.GetBaseline(statement)).IsEqualTo(2u);
            await Assert.That(baselines.GetBaseline(statement.GetFirstToken())).IsEqualTo(2u);
        }

        await Assert.That(baselines.GetBaseline(body.OpenBraceToken)).IsEqualTo(1u);
        await Assert.That(baselines.GetBaseline(body.CloseBraceToken)).IsEqualTo(1u);
    }
}

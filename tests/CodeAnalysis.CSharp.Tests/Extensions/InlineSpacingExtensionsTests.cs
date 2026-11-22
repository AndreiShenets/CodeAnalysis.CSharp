using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public sealed class InlineSpacingExtensionsTests
{
    [Test]
    public async Task WithInlineSpacing_sets_excess_spaces_to_one_space()
    {
        VariableDeclarationSyntax declaration =
            CSharpSyntaxTree.ParseFirst<VariableDeclarationSyntax>("class C { int     x; }");

        await Assert.That(Gap(declaration.Type.GetLastToken(), declaration.Variables[0].Identifier, InlineSeparator.Space))
            .IsEqualTo(" ");
    }

    [Test]
    public async Task WithInlineSpacing_sets_tabs_and_mixed_whitespace_to_one_space()
    {
        VariableDeclarationSyntax declaration =
            CSharpSyntaxTree.ParseFirst<VariableDeclarationSyntax>("class C { int \t \tx; }");

        await Assert.That(Gap(declaration.Type.GetLastToken(), declaration.Variables[0].Identifier, InlineSeparator.Space))
            .IsEqualTo(" ");
    }

    [Test]
    public async Task WithInlineSpacing_inserts_a_missing_space()
    {
        BinaryExpressionSyntax binary =
            CSharpSyntaxTree.ParseFirst<BinaryExpressionSyntax>("class C { int x = a+b; }");

        await Assert.That(Gap(binary.Left.GetLastToken(), binary.OperatorToken, InlineSeparator.Space))
            .IsEqualTo(" ");
    }

    [Test]
    public async Task WithInlineSpacing_removes_whitespace_for_no_separator()
    {
        ParameterListSyntax parameters =
            CSharpSyntaxTree.ParseFirst<ParameterListSyntax>("class C { void M( \t ) { } }");

        await Assert.That(Gap(parameters.OpenParenToken, parameters.CloseParenToken, InlineSeparator.None))
            .IsEqualTo("");
    }

    [Test]
    public async Task WithInlineSpacing_moves_the_separator_out_of_the_right_token_leading_trivia()
    {
        SyntaxToken left = SyntaxFactory.Identifier("a");

        SyntaxToken right =
            SyntaxFactory.Token(SyntaxKind.PlusToken)
                .WithLeadingTrivia(SyntaxFactory.Whitespace("   "));

        (SyntaxToken newLeft, SyntaxToken newRight) = left.WithInlineSpacing(right, InlineSeparator.Space);

        await Assert.That(newLeft.TrailingTrivia.ToFullString()).IsEqualTo(" ");
        await Assert.That(newRight.LeadingTrivia.ToFullString()).IsEqualTo("");
    }

    [Test]
    public async Task WithInlineSpacing_keeps_a_gap_that_crosses_a_line_break()
    {
        BinaryExpressionSyntax binary =
            CSharpSyntaxTree.ParseFirst<BinaryExpressionSyntax>("class C\n{\n    int x = a   \n        +b;\n}");

        await Assert.That(Gap(binary.Left.GetLastToken(), binary.OperatorToken, InlineSeparator.Space))
            .IsEqualTo("   \n        ");
    }

    [Test]
    public async Task WithInlineSpacing_keeps_a_gap_with_a_comment()
    {
        BinaryExpressionSyntax binary =
            CSharpSyntaxTree.ParseFirst<BinaryExpressionSyntax>("class C { int x = a    /*keep*/  +b; }");

        await Assert.That(Gap(binary.Left.GetLastToken(), binary.OperatorToken, InlineSeparator.Space))
            .IsEqualTo("    /*keep*/  ");
    }

    [Test]
    public async Task WithInlineSpacing_returns_equivalent_tokens_when_the_gap_is_already_correct()
    {
        BinaryExpressionSyntax binary =
            CSharpSyntaxTree.ParseFirst<BinaryExpressionSyntax>("class C { int x = a + b; }");

        SyntaxToken left = binary.Left.GetLastToken();

        (SyntaxToken newLeft, SyntaxToken newRight) = left.WithInlineSpacing(binary.OperatorToken, InlineSeparator.Space);

        await Assert.That(newLeft.IsEquivalentTo(left)).IsTrue();
        await Assert.That(newRight.IsEquivalentTo(binary.OperatorToken)).IsTrue();
    }

    private static string Gap(SyntaxToken left, SyntaxToken right, InlineSeparator separator)
    {
        (SyntaxToken newLeft, SyntaxToken newRight) = left.WithInlineSpacing(right, separator);

        return newLeft.TrailingTrivia.ToFullString() + newRight.LeadingTrivia.ToFullString();
    }
}

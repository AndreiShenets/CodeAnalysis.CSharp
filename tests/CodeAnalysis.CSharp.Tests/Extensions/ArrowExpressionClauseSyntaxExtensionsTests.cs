using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public sealed class ArrowExpressionClauseSyntaxExtensionsTests
{
    [Test]
    public async Task Reformat_introduces_expression_break_without_changing_host_or_expression_interior()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    string M() =>	/* keep */ string.Concat(
                  "first",
                 "last"
                )  ; // end
                }
                """
            );

        ArrowExpressionClauseSyntax body = node.ExpressionBody!;
        FormattingOptions options = new(120, IndentStyle.Space, 4, null);

        (ArrowExpressionClauseSyntax result, bool changed) =
            body.Reformat(options, 2, false, true, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ArrowToken.TrailingTrivia.ToFullString()).IsEqualTo("\t/* keep */\n");
        await Assert.That(result.Expression.GetLeadingTrivia().ToFullString()).IsEqualTo("        ");
        await Assert.That(result.Expression.WithoutLeadingTrivia().ToFullString()).IsEqualTo(body.Expression.WithoutLeadingTrivia().ToFullString());

        MethodDeclarationSyntax composed = node.WithExpressionBody(result);

        await Assert.That(composed.GetLastHeaderSyntaxNode().ToFullString()).IsEqualTo(node.GetLastHeaderSyntaxNode().ToFullString());
        await Assert.That(composed.SemicolonToken.ToFullString()).IsEqualTo(node.SemicolonToken.ToFullString());

        (_, bool changedAgain) =
            composed.ExpressionBody!.Reformat(options, 2, false, true, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(changedAgain).IsFalse();
    }

    [Test]
    [Arguments("\n")]
    [Arguments("\r\n")]
    [Arguments("\r")]
    public async Task Reformat_joins_leading_arrow_without_changing_expression_interiors_or_host(string lineEnding)
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    string M()
                        =>

                        string.Concat(
                  "first",
                 "second"
                )  ; // end
                }
                """.ReplaceLineEndings(lineEnding)
            );

        ArrowExpressionClauseSyntax body = node.ExpressionBody!;
        FormattingOptions options = new(120, IndentStyle.Space, 4, null);

        (ArrowExpressionClauseSyntax result, bool changed) =
            body.Reformat(options, 2, true, false, SyntaxFactory.EndOfLine(lineEnding), CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ArrowToken.TrailingTrivia.ToFullString()).IsEqualTo(" ");
        await Assert.That(result.Expression.ToFullString()).IsEqualTo(body.Expression.WithoutLeadingTrivia().ToFullString());
        await Assert.That(result.GetLeadingTrivia().ToFullString()).IsEqualTo(body.GetLeadingTrivia().ToFullString());

        MethodDeclarationSyntax composed = node.WithExpressionBody(result);

        await Assert.That(composed.GetLastHeaderSyntaxNode().ToFullString()).IsEqualTo(node.GetLastHeaderSyntaxNode().ToFullString());
        await Assert.That(composed.SemicolonToken.ToFullString()).IsEqualTo(node.SemicolonToken.ToFullString());

        (_, bool changedAgain) =
            composed.ExpressionBody!.Reformat(options, 2, true, false, SyntaxFactory.EndOfLine(lineEnding), CancellationToken.None);

        await Assert.That(changedAgain).IsFalse();
    }

    [Test]
    [Arguments("")]
    [Arguments(" where T : class")]
    [Arguments(" where T : class where U : class")]
    public async Task ReformatPlacement_changes_only_clause_leading_trivia(string constraints)
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                $$"""
                class C
                {
                    string M<T, U>(){{constraints}} /* header */

                => /* body */ string.Concat(
                  "first",
                 "second"
                )  ; // end
                }
                """
            );

        ArrowExpressionClauseSyntax body = node.ExpressionBody!;
        FormattingOptions options = new(120, IndentStyle.Space, 4, null);

        (ArrowExpressionClauseSyntax result, bool changed) =
            body.ReformatPlacement(options, 2, true, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await Assert.That(result.GetLeadingTrivia().ToFullString()).IsEqualTo("        ");
        await Assert.That(result.WithLeadingTrivia(body.GetLeadingTrivia()).ToFullString()).IsEqualTo(body.ToFullString());

        MethodDeclarationSyntax composed = node.WithExpressionBody(result);

        await Assert.That(composed.GetLastHeaderSyntaxNode().ToFullString()).IsEqualTo(node.GetLastHeaderSyntaxNode().ToFullString());
        await Assert.That(composed.SemicolonToken.ToFullString()).IsEqualTo(node.SemicolonToken.ToFullString());

        (_, bool changedAgain) =
            composed.ExpressionBody!.ReformatPlacement(options, 2, true, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(changedAgain).IsFalse();
    }
}

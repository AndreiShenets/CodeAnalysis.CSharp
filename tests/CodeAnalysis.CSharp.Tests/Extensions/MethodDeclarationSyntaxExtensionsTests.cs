using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public sealed class MethodDeclarationSyntaxExtensionsTests
{
    [Test]
    [Arguments("")]
    [Arguments(" where T : class")]
    [Arguments(" where T : class where U : class")]
    public async Task ReformatExpressionBodyPlacement_changes_only_header_trivia(string constraints)
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                $$"""
                class C
                {
                    string M<T, U>(){{constraints}} /* header */ => /* body */ string.Concat(
                  "first",
                 "second"
                )  ; // end
                }
                """
            );

        FormattingOptions options = new(120, IndentStyle.Space, 4, null);

        (MethodDeclarationSyntax result, bool changed) =
            node.ReformatExpressionBodyPlacement(options, 1, true, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await Assert.That(result.GetLastHeaderSyntaxNode().GetTrailingTrivia().ToFullString()).IsEqualTo(" /* header */\n");
        await Assert.That(result.ExpressionBody!.ToFullString()).IsEqualTo(node.ExpressionBody!.ToFullString());
        await Assert.That(result.SemicolonToken.ToFullString()).IsEqualTo(node.SemicolonToken.ToFullString());

        (_, bool changedAgain) =
            result.ReformatExpressionBodyPlacement(options, 1, true, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(changedAgain).IsFalse();
    }
}

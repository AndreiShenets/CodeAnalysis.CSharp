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
    public async Task ReformatNamePlacement_preserves_opaque_parameter_list_interior()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    public static void Method( // opening
                 int first // first
                ,

                #pragma warning disable CS0618
                  /* second
                 unchanged */ int second
                 ) { }
                }
                """
            );

        MethodDeclarationSyntax expected =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    public static void
                        Method( // opening
                 int first // first
                ,

                #pragma warning disable CS0618
                  /* second
                 unchanged */ int second
                 ) { }
                }
                """
            );

        FormattingOptions options = new(25, IndentStyle.Space, 4, null);

        (MethodDeclarationSyntax result, bool changed) =
            node.ReformatNamePlacement(options, 1, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo(expected.ToFullString());
        await Assert.That(result.ParameterList.ToFullString()).IsEqualTo(node.ParameterList.ToFullString());
    }

    [Test]
    public async Task ReformatHeader_preserves_ref_return_type_interior()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    int value;
                    public
                ref  int M() => ref value;
                }
                """
            );

        MethodDeclarationSyntax expected =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    int value;
                    public
                        ref  int M() => ref value;
                }
                """
            );

        FormattingOptions options = new(120, IndentStyle.Space, 4, null);

        (MethodDeclarationSyntax result, bool changed) =
            node.ReformatHeader(options, 1, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo(expected.ToFullString());
        await Assert.That(result.ReturnType.WithoutLeadingTrivia().ToFullString())
            .IsEqualTo(node.ReturnType.WithoutLeadingTrivia().ToFullString());

        (_, bool changedAgain) =
            result.ReformatHeader(options, 1, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(changedAgain).IsFalse();
    }

    [Test]
    public async Task ReformatHeader_preserves_ref_readonly_return_type_interior()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    int value;
                    public
                ref
                 readonly  int M() => ref value;
                }
                """
            );

        MethodDeclarationSyntax expected =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    int value;
                    public
                        ref
                 readonly  int M() => ref value;
                }
                """
            );

        FormattingOptions options = new(120, IndentStyle.Space, 4, null);

        (MethodDeclarationSyntax result, bool changed) =
            node.ReformatHeader(options, 1, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo(expected.ToFullString());
        await Assert.That(result.ReturnType.WithoutLeadingTrivia().ToFullString())
            .IsEqualTo(node.ReturnType.WithoutLeadingTrivia().ToFullString());

        (_, bool changedAgain) =
            result.ReformatHeader(options, 1, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(changedAgain).IsFalse();
    }

    [Test]
    public async Task ReformatHeader_preserves_lf_ref_type_interior()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                "class C\n{\n    public\n\nref\n readonly int M() { throw new System.Exception(); }\n}"
            );

        MethodDeclarationSyntax expected =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                "class C\n{\n    public\n        ref\n readonly int M() { throw new System.Exception(); }\n}"
            );

        FormattingOptions options = new(120, IndentStyle.Space, 4, null);

        (MethodDeclarationSyntax result, bool changed) =
            node.ReformatHeader(options, 1, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo(expected.ToFullString());
        await Assert.That(result.ReturnType.WithoutLeadingTrivia().ToFullString())
            .IsEqualTo(node.ReturnType.WithoutLeadingTrivia().ToFullString());

        (_, bool changedAgain) =
            result.ReformatHeader(options, 1, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(changedAgain).IsFalse();
    }

    [Test]
    public async Task ReformatHeader_preserves_crlf_ref_type_interior()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                "class C\r\n{\r\n    public\r\n\r\nref\r\n readonly int M() { throw new System.Exception(); }\r\n}"
            );

        MethodDeclarationSyntax expected =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                "class C\r\n{\r\n    public\r\n        ref\r\n readonly int M() { throw new System.Exception(); }\r\n}"
            );

        FormattingOptions options = new(120, IndentStyle.Space, 4, null);

        (MethodDeclarationSyntax result, bool changed) =
            node.ReformatHeader(options, 1, SyntaxFactory.EndOfLine("\r\n"), CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo(expected.ToFullString());
        await Assert.That(result.ReturnType.WithoutLeadingTrivia().ToFullString())
            .IsEqualTo(node.ReturnType.WithoutLeadingTrivia().ToFullString());

        (_, bool changedAgain) =
            result.ReformatHeader(options, 1, SyntaxFactory.EndOfLine("\r\n"), CancellationToken.None);

        await Assert.That(changedAgain).IsFalse();
    }

    [Test]
    public async Task ReformatHeader_preserves_cr_ref_type_interior()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                "class C\r{\r    public\r\rref\r readonly int M() { throw new System.Exception(); }\r}"
            );

        MethodDeclarationSyntax expected =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                "class C\r{\r    public\r        ref\r readonly int M() { throw new System.Exception(); }\r}"
            );

        FormattingOptions options = new(120, IndentStyle.Space, 4, null);

        (MethodDeclarationSyntax result, bool changed) =
            node.ReformatHeader(options, 1, SyntaxFactory.EndOfLine("\r"), CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo(expected.ToFullString());
        await Assert.That(result.ReturnType.WithoutLeadingTrivia().ToFullString())
            .IsEqualTo(node.ReturnType.WithoutLeadingTrivia().ToFullString());

        (_, bool changedAgain) =
            result.ReformatHeader(options, 1, SyntaxFactory.EndOfLine("\r"), CancellationToken.None);

        await Assert.That(changedAgain).IsFalse();
    }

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

using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public class MethodDeclarationSyntaxExtensionsTests
{
    [Test]
    public Task ReformatHeader_preserves_ref_return_type_interior() =>
        VerifyHeaderAsync(
            """
            class C
            {
                int value;
                public
            ref  int M() => ref value;
            }
            """,
            """
            class C
            {
                int value;
                public
                    ref  int M() => ref value;
            }
            """,
            changed: true
        );

    [Test]
    public Task ReformatHeader_preserves_ref_readonly_return_type_interior() =>
        VerifyHeaderAsync(
            """
            class C
            {
                int value;
                public
            ref
             readonly  int M() => ref value;
            }
            """,
            """
            class C
            {
                int value;
                public
                    ref
             readonly  int M() => ref value;
            }
            """,
            changed: true
        );

    [Test]
    public Task ReformatHeader_preserves_ref_type_breaks_blank_lines_indentation_and_comments() =>
        VerifyHeaderAsync(
            """
            class C
            {
                public

            ref // retained

             readonly /* interior
              unchanged */

               int M() { throw new System.Exception(); }
            }
            """,
            """
            class C
            {
                public
                    ref // retained

             readonly /* interior
              unchanged */

               int M() { throw new System.Exception(); }
            }
            """,
            changed: true
        );

    [Test]
    public Task ReformatHeader_does_not_diagnose_malformed_formatting_only_inside_ref_type() =>
        VerifyHeaderAsync(
            """
            class C
            {
                public
                    ref // retained

             readonly /* interior
              unchanged */

               int M()
                { throw new System.Exception(); }
            }
            """,
            """
            class C
            {
                public
                    ref // retained

             readonly /* interior
              unchanged */

               int M()
                { throw new System.Exception(); }
            }
            """,
            changed: false
        );

    [Test]
    public Task ReformatHeader_preserves_authored_ref_readonly_underlying_type_break() =>
        VerifyHeaderAsync(
            """
            class C
            {
                public
                    ref readonly
                    int GetValue()
                { throw new System.Exception(); }
            }
            """,
            """
            class C
            {
                public
                    ref readonly
                    int GetValue()
                { throw new System.Exception(); }
            }
            """,
            changed: false
        );

    [Test]
    public async Task ReformatReturnTypePlacement_moves_whole_ref_type_without_rewriting_interior()
    {
        const string source =
            """
            class C
            {
                public static ref // retained

             int GetValue() { throw new System.Exception(); }
            }
            """;

        MethodDeclarationSyntax method = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(source);
        (MethodDeclarationSyntax result, bool changed) =
            method.ReformatReturnTypePlacement(DefaultOptions, 1, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await Assert.That(method.SyntaxTree.GetRoot().ReplaceNode(method, result).ToFullString()).IsEqualTo(
            """
            class C
            {
                public static
                    ref // retained

             int GetValue() { throw new System.Exception(); }
            }
            """
        );
    }

    [Test]
    public async Task ReformatReturnTypePlacement_moves_whole_ref_readonly_type_without_rewriting_interior()
    {
        const string source =
            """
            class C
            {
                public static ref

             readonly /* retained
            interior */
              System . Int32 GetValue() { throw new System.Exception(); }
            }
            """;

        MethodDeclarationSyntax method = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(source);
        (MethodDeclarationSyntax result, bool changed) =
            method.ReformatReturnTypePlacement(DefaultOptions, 1, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await Assert.That(method.SyntaxTree.GetRoot().ReplaceNode(method, result).ToFullString()).IsEqualTo(
            """
            class C
            {
                public static
                    ref

             readonly /* retained
            interior */
              System . Int32 GetValue() { throw new System.Exception(); }
            }
            """
        );
    }

    [Test]
    public Task ReformatHeader_infers_crlf_without_changing_ref_type_owned_endings() =>
        VerifyHeaderAsync(
            "class C\r\n{\r\n    public\r\n\r\nref\r readonly int M() { throw new System.Exception(); }\r\n}",
            "class C\r\n{\r\n    public\r\n        ref\r readonly int M() { throw new System.Exception(); }\r\n}",
            changed: true
        );

    [Test]
    public Task ReformatHeader_infers_cr_without_changing_ref_type_owned_endings() =>
        VerifyHeaderAsync(
            "class C\r{\r    public\r\rref\n readonly int M() { throw new System.Exception(); }\r}",
            "class C\r{\r    public\r        ref\n readonly int M() { throw new System.Exception(); }\r}",
            changed: true
        );

    [Test]
    public async Task ReformatHeader_normalizes_only_method_owned_endings_preserving_ref_type_interior()
    {
        const string source =
            "class C\n{\n    public\r\n\r\nref // retained\r\n\r\n readonly /* interior\runchanged */\r int M() { throw new System.Exception(); }\n}";

        MethodDeclarationSyntax method = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(source);
        FormattingOptions options = new(120, IndentStyle.Space, 4, "\n");
        (MethodDeclarationSyntax result, bool changed) =
            method.ReformatHeader(options, 1, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await Assert.That(method.SyntaxTree.GetRoot().ReplaceNode(method, result).ToFullString()).IsEqualTo(
            "class C\n{\n    public\n        ref // retained\r\n\r\n readonly /* interior\runchanged */\r int M() { throw new System.Exception(); }\n}"
        );
    }

    private static FormattingOptions DefaultOptions { get; } = new(120, IndentStyle.Space, 4, null);

    private static async Task VerifyHeaderAsync(string source, string expected, bool changed)
    {
        MethodDeclarationSyntax method = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(source);
        (MethodDeclarationSyntax result, bool actualChanged) =
            method.ReformatHeader(DefaultOptions, 1, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(actualChanged).IsEqualTo(changed);
        await Assert.That(method.SyntaxTree.GetRoot().ReplaceNode(method, result).ToFullString()).IsEqualTo(expected);
    }
}

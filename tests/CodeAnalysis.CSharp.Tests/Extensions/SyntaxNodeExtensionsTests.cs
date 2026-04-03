using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public sealed class SyntaxNodeExtensionsTests
{
    [Test]
    public async Task HasMultilineSpan_returns_false_for_single_line_node()
    {
        LocalDeclarationStatementSyntax node =
            ParseFirstLocalDeclaration(
                """
                class C
                {
                    void M()
                    {
                        var value = 1;
                    }
                }
                """
            );

        await Assert.That(node.HasMultilineSpan(CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task HasMultilineSpan_returns_true_for_multiline_node()
    {
        LocalDeclarationStatementSyntax node =
            ParseFirstLocalDeclaration(
                """
                class C
                {
                    void M()
                    {
                        var value =
                            1;
                    }
                }
                """
            );

        await Assert.That(node.HasMultilineSpan(CancellationToken.None)).IsTrue();
    }

    [Test]
    public async Task HasMultilineFullSpan_includes_leading_trivia()
    {
        LocalDeclarationStatementSyntax node =
            ParseFirstLocalDeclaration(
                """
                class C
                {
                    void M()
                    {
                        // comment
                        var value = 1;
                    }
                }
                """
            );

        await Assert.That(node.HasMultilineSpan(CancellationToken.None)).IsFalse();
        await Assert.That(node.HasMultilineFullSpan(CancellationToken.None)).IsTrue();
    }

    [Test]
    public async Task HasMultilineFullSpan_includes_trailing_trivia()
    {
        LocalDeclarationStatementSyntax node =
            ParseFirstLocalDeclaration(
                """
                class C
                {
                    void M()
                    {
                        var value = 1; /* test
                        comment */
                    }
                }
                """
            );

        await Assert.That(node.HasMultilineSpan(CancellationToken.None)).IsFalse();
        await Assert.That(node.HasMultilineFullSpan(CancellationToken.None)).IsTrue();
    }

    [Test]
    public async Task GetLineIndentation_returns_leading_whitespace()
    {
        LocalDeclarationStatementSyntax node =
            ParseFirstLocalDeclaration(
                """
                class C
                {
                    void M()
                    {
                        var value = 1;
                    }
                }
                """
            );

        await Assert.That(node.GetLineIndentation(null!, CancellationToken.None)).IsEqualTo("        ");
    }

    [Test]
    public async Task GetLineIndentation_treats_leading_block_comment_as_indentation_prefix()
    {
        LocalDeclarationStatementSyntax node =
            ParseFirstLocalDeclaration(
                """
                class C
                {
                    void M()
                    { /*
                comment*/   var value = 1;
                    }
                }
                """
            );

        await Assert.That(node.GetLineIndentation(null!, CancellationToken.None)).IsEqualTo("            ");
    }

    [Test]
    public async Task GetLineIndentation_ignores_preceding_tokens_when_node_starts_mid_line()
    {
        InvocationExpressionSyntax node =
            ParseFirstInvocation(
                """
                class C
                {
                    void M()
                    {
                        var value = GetValue();
                    }

                    private static string GetValue() => $"{left}:{right}";
                }
                """
            );

        await Assert.That(node.GetLineIndentation(null!, CancellationToken.None)).IsEqualTo("        ");
    }

    private static LocalDeclarationStatementSyntax ParseFirstLocalDeclaration(string source)
        => CSharpSyntaxTree.ParseText(source)
            .GetRoot()
            .DescendantNodes()
            .OfType<LocalDeclarationStatementSyntax>()
            .Single();

    private static InvocationExpressionSyntax ParseFirstInvocation(string source)
        => CSharpSyntaxTree.ParseText(source)
            .GetRoot()
            .DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .Single();
}

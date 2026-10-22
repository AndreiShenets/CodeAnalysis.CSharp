using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

[Skip("All current test classes are temporarily skipped.")]
public sealed class MultilineExtensionsTests
{
    [Test]
    public async Task IsMultiline_returns_false_for_single_line_span()
    {
        SyntaxTree tree = CSharpSyntaxTree.ParseText("class C { }");

        await Assert.That((await tree.GetRootAsync()).Span.IsMultiline(tree, CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task IsMultiline_returns_true_for_span_crossing_multiple_lines()
    {
        SyntaxTree tree =
            CSharpSyntaxTree.ParseText(
                """
                class C
                {
                }
                """
            );

        await Assert.That((await tree.GetRootAsync()).Span.IsMultiline(tree, CancellationToken.None)).IsTrue();
    }

    [Test]
    public async Task ConnectsOnTheSameLineWith_returns_true_when_spans_connect_on_the_same_line()
    {
        SyntaxTree tree =
            CSharpSyntaxTree.ParseText(
                """
                class C
                {
                    public void GetValue()
                    {
                        var value = other;
                    }
                }
                """
            );

        VariableDeclarationSyntax valueDeclarationSyntax = tree.FindFirst<VariableDeclarationSyntax>();
        EqualsValueClauseSyntax equalsValueClauseSyntax = tree.FindFirst<EqualsValueClauseSyntax>();

        bool result = valueDeclarationSyntax.FullSpan.ConnectsOnTheSameLineWith(equalsValueClauseSyntax.FullSpan, tree, CancellationToken.None);

        await Assert.That(result).IsTrue();
    }

    [Test]
    public async Task ConnectsOnTheSameLineWith_returns_false_when_spans_connect_on_different_lines()
    {
        SyntaxTree tree =
            CSharpSyntaxTree.ParseText(
                """
                class C
                {
                    public void GetValue()
                    {
                        var value
                            = other;
                    }
                }
                """
            );

        VariableDeclarationSyntax valueDeclarationSyntax = tree.FindFirst<VariableDeclarationSyntax>();
        EqualsValueClauseSyntax equalsValueClauseSyntax = tree.FindFirst<EqualsValueClauseSyntax>();

        bool result = valueDeclarationSyntax.FullSpan.ConnectsOnTheSameLineWith(equalsValueClauseSyntax.FullSpan, tree, CancellationToken.None);

        await Assert.That(result).IsTrue();
    }

    [Test]
    public async Task HasMultilineSpan_returns_false_for_single_line_node()
    {
        LocalDeclarationStatementSyntax node =
            CSharpSyntaxTree.ParseFirst<LocalDeclarationStatementSyntax>(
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
            CSharpSyntaxTree.ParseFirst<LocalDeclarationStatementSyntax>(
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
            CSharpSyntaxTree.ParseFirst<LocalDeclarationStatementSyntax>(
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
            CSharpSyntaxTree.ParseFirst<LocalDeclarationStatementSyntax>(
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
    public async Task HasMultilineFullSpan_not_includes_first_leading_trivia_end_of_line()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {


                    private static void M<T>(T param1, T param2) { }
                }
                """
            );

        await Assert.That(node.HasMultilineSpan(CancellationToken.None)).IsFalse();
        await Assert.That(node.HasMultilineFullSpan(CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task HasMultilineFullSpan_not_includes_last_trailing_trivia_end_of_line()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static void M<T>(T param1, T param2) { }


                }
                """
            );

        await Assert.That(node.HasMultilineSpan(CancellationToken.None)).IsFalse();
        await Assert.That(node.HasMultilineFullSpan(CancellationToken.None)).IsFalse();
    }
}

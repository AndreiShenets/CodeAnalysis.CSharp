using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.MethodDeclaration.ExpressionBody;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public async Task GetIndentCount_for_line_leading_code_after_boundary_comments()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    string M()
                        /* arrow */ =>
                        /* expression */ string.Empty;
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ExpressionBody!.Expression)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ExpressionBody!)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_single_line()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static string MethodUnderTest() => string.Empty;
                }
                """
            );

        ArrowExpressionClauseSyntax body = node.ExpressionBody ?? throw new UnreachableException();

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        uint indentCount = walker.GetIndentCount(body);

        await Assert.That(indentCount).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_arrow_on_new_line()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static string MethodUnderTest()
                        => string.Empty;
                }
                """
            );

        ArrowExpressionClauseSyntax body = node.ExpressionBody ?? throw new UnreachableException();

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        uint indentCount = walker.GetIndentCount(body);

        await Assert.That(indentCount).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_arrow_on_same_line()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static string MethodUnderTest() =>
                        string.Empty;
                }
                """
            );

        ArrowExpressionClauseSyntax body = node.ExpressionBody ?? throw new UnreachableException();

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        uint indentCount = walker.GetIndentCount(body);

        await Assert.That(indentCount).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_expression_with_arrow_on_new_line()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static string MethodUnderTest()
                        => string.Empty;
                }
                """
            );

        ArrowExpressionClauseSyntax body = node.ExpressionBody ?? throw new UnreachableException();
        ExpressionSyntax expression = body.Expression;

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        uint indentCount = walker.GetIndentCount(expression);

        await Assert.That(indentCount).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_expression_with_arrow_on_same_line()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static string MethodUnderTest() =>
                        string.Empty;
                }
                """
            );

        ArrowExpressionClauseSyntax body = node.ExpressionBody ?? throw new UnreachableException();
        ExpressionSyntax expression = body.Expression;

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        uint indentCount = walker.GetIndentCount(expression);

        await Assert.That(indentCount).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_inline_expression()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            class C
            {
                string M() => string.Empty;
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ExpressionBody!.Expression)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_leading_arrow_after_deep_constraints()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            class C
            {
                public static
                    string
                    M<T, U>()
                        where T : class
                        where U : class
                    => string.Empty;
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ExpressionBody!)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ExpressionBody!.Expression)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_expression_after_trailing_arrow_and_deep_constraints()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            class C
            {
                string
                    M<T>()
                        where T : class =>
                    string.Empty;
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ExpressionBody!.Expression)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_expression_after_leading_arrow_and_line_comment()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            class C
            {
                string M()
                    => // explanation
                    string.Empty;
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ExpressionBody!.Expression)).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_expression_after_leading_arrow_and_standalone_comment()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            class C
            {
                string M()
                    =>
                    /* explanation */
                    string.Empty;
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ExpressionBody!.Expression)).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_expression_after_leading_arrow_and_directive()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            class C
            {
                string M()
                    =>
            #if true
                    string.Empty
            #else
                 "disabled"
            #endif
                    ;
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ExpressionBody!.Expression)).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_isolated_arrow_and_expression_adds_one_level()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            class C
            {
                string M()
                    =>

            string.Empty;
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ExpressionBody!.Expression)).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_expression_ignores_attribute_and_literal_lines()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            class C
            {
                [System.Obsolete("old")]
                string M(
            int value) =>
                    @"first
            second";
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ExpressionBody!.Expression)).IsEqualTo(2u);
    }
    [Test]
    public async Task GetIndentCount_for_inline_expression_separated_with_tabs()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            class C
            {
            	int M()	=>	0;
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ExpressionBody!)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.ExpressionBody!.Expression)).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_for_leading_arrow_with_tabs()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            class C
            {
            	int M()
            		=> 0;
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ExpressionBody!)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ExpressionBody!.Expression)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_expression_after_trailing_arrow_with_tabs()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            class C
            {
            	int M() =>
            		0;
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ExpressionBody!)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.ExpressionBody!.Expression)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_expression_after_leading_arrow_comment_with_tabs()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            class C
            {
            	int M()
            		=> // explanation
            		0;
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ExpressionBody!.Expression)).IsEqualTo(3u);
    }

    [Test]
    public async Task GetIndentCount_for_expression_with_mixed_indentation()
    {
        MethodDeclarationSyntax node = CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
            """
            class C
            {
            	int M() =>
             	 	0;
            }
            """
        );
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ExpressionBody!.Expression)).IsEqualTo(2u);
    }
}

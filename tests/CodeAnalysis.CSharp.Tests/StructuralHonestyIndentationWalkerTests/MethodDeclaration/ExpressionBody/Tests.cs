using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.MethodDeclaration.ExpressionBody;

public class Tests
{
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

        StructuralHonestyIndentationWalker walker = new(body, CancellationToken.None);

        uint indentCount = walker.GetIndentCount(node);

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

        StructuralHonestyIndentationWalker walker = new(body, CancellationToken.None);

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

        StructuralHonestyIndentationWalker walker = new(body, CancellationToken.None);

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

        StructuralHonestyIndentationWalker walker = new(expression, CancellationToken.None);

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

        StructuralHonestyIndentationWalker walker = new(expression, CancellationToken.None);

        uint indentCount = walker.GetIndentCount(expression);

        await Assert.That(indentCount).IsEqualTo(2u);
    }
}

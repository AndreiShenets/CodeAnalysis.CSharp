using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.MethodDeclaration.Body;

public class Tests
{
    [Test]
    public async Task GetIndentCount_return_correct_value_for_single_line_in_class_declaration()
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

        BlockSyntax body = node.Body ?? throw new UnreachableException();

        StructuralHonestyIndentationWalker walker = new(body, CancellationToken.None);

        uint indentCount = walker.GetIndentCount(body);

        await Assert.That(indentCount).IsEqualTo(1u);
    }

    [Test]
    public async Task GetIndentCount_return_correct_value_for_canonical_multiline_in_class_declaration()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static void M<T>(T param1, T param2) 
                    {
                    }
                }
                """
            );

        BlockSyntax body = node.Body ?? throw new UnreachableException();

        StructuralHonestyIndentationWalker walker = new(body, CancellationToken.None);

        uint indentCount = walker.GetIndentCount(body);

        await Assert.That(indentCount).IsEqualTo(1u);
    }
}

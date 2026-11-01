using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.NamespaceDeclaration;

public class WalkerTests
{
    [Test]
    public async Task Braces_and_optional_semicolon_use_declaration_baseline_while_entries_add_one_level()
    {
        NamespaceDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<NamespaceDeclarationSyntax>(
                """
                    namespace Example
                        {
                extern alias First;
                      using System;
                          class C { }
                        }
                        ;
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(node.NamespaceKeyword)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(node.Name)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(node.OpenBraceToken)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(node.CloseBraceToken)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(node.SemicolonToken)).IsEqualTo(0u);

        foreach (SyntaxNode entry in node.Externs.Cast<SyntaxNode>().Concat(node.Usings).Concat(node.Members))
        {
            await Assert.That(walker.GetIndentCount(entry)).IsEqualTo(1u);
            await Assert.That(walker.GetIndentCount(entry.GetFirstToken())).IsEqualTo(1u);
        }
    }

    [Test]
    public async Task Nested_continued_name_does_not_shift_body_or_terminator_baselines()
    {
        NamespaceDeclarationSyntax outer =
            (NamespaceDeclarationSyntax)CSharpSyntaxTree.ParseText(
                """
                namespace Outer
                {
                namespace
                Inner
                {
                struct S { }
                }
                ;
                }
                """
            ).GetCompilationUnitRoot().Members[0];

        NamespaceDeclarationSyntax node = (NamespaceDeclarationSyntax)outer.Members[0];
        StructuralHonestyIndentationWalker childFirst = new(CancellationToken.None);
        StructuralHonestyIndentationWalker parentFirst = new(CancellationToken.None);

        await Assert.That(childFirst.GetIndentCount(node.Name)).IsEqualTo(2u);
        await Assert.That(childFirst.GetIndentCount(node)).IsEqualTo(1u);
        await Assert.That(parentFirst.GetIndentCount(node)).IsEqualTo(1u);
        await Assert.That(parentFirst.GetIndentCount(node.Name)).IsEqualTo(2u);
        await Assert.That(parentFirst.GetIndentCount(node.OpenBraceToken)).IsEqualTo(1u);
        await Assert.That(parentFirst.GetIndentCount(node.CloseBraceToken)).IsEqualTo(1u);
        await Assert.That(parentFirst.GetLeadingTriviaIndentCount(node.CloseBraceToken)).IsEqualTo(2u);
        await Assert.That(parentFirst.GetIndentCount(node.SemicolonToken)).IsEqualTo(1u);
        await Assert.That(parentFirst.GetLeadingTriviaIndentCount(node.SemicolonToken)).IsEqualTo(1u);
        await Assert.That(parentFirst.GetIndentCount(node.Members[0])).IsEqualTo(2u);
    }
}

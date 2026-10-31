using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.FileScopedNamespaceDeclaration;

public class WalkerTests
{
    [Test]
    public async Task Namespace_direct_entries_add_no_indentation_level()
    {
        FileScopedNamespaceDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<FileScopedNamespaceDeclarationSyntax>(
                """
                    namespace Example;
                        extern alias First;
                      using System;
                          class C
                {
                    void M() { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(node.NamespaceKeyword)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(node.Name)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(node.SemicolonToken)).IsEqualTo(0u);

        foreach (SyntaxNode entry in node.Externs.Cast<SyntaxNode>().Concat(node.Usings).Concat(node.Members))
        {
            await Assert.That(walker.GetIndentCount(entry)).IsEqualTo(0u);
            await Assert.That(walker.GetIndentCount(entry.GetFirstToken())).IsEqualTo(0u);
        }

        ClassDeclarationSyntax member = (ClassDeclarationSyntax)node.Members[0];

        await Assert.That(walker.GetIndentCount(member.Members[0])).IsEqualTo(1u);
    }

    [Test]
    public async Task Name_continuation_does_not_change_semicolon_or_entry_baselines()
    {
        FileScopedNamespaceDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<FileScopedNamespaceDeclarationSyntax>(
                """
                namespace
                        Example.Services
                        ;
                        using System;
                        class C { }
                """
            );

        StructuralHonestyIndentationWalker childFirst = new(CancellationToken.None);
        StructuralHonestyIndentationWalker parentFirst = new(CancellationToken.None);

        await Assert.That(childFirst.GetIndentCount(node.Name)).IsEqualTo(1u);
        await Assert.That(childFirst.GetIndentCount(node.Name.GetFirstToken())).IsEqualTo(1u);
        await Assert.That(childFirst.GetIndentCount(node)).IsEqualTo(0u);
        await Assert.That(parentFirst.GetIndentCount(node)).IsEqualTo(0u);
        await Assert.That(parentFirst.GetIndentCount(node.Name)).IsEqualTo(1u);
        await Assert.That(parentFirst.GetIndentCount(node.SemicolonToken)).IsEqualTo(0u);
        await Assert.That(parentFirst.GetLeadingTriviaIndentCount(node.SemicolonToken)).IsEqualTo(0u);
        await Assert.That(parentFirst.GetIndentCount(node.Usings[0])).IsEqualTo(0u);
        await Assert.That(parentFirst.GetIndentCount(node.Members[0])).IsEqualTo(0u);
    }
}

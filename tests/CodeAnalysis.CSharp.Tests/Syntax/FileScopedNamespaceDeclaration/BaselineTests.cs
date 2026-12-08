using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FileScopedNamespaceDeclaration;

public class BaselineTests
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(node))
            .IsEqualTo(0u);

        await Assert
            .That(baselines.GetBaseline(node.NamespaceKeyword))
            .IsEqualTo(0u);

        await Assert.That(baselines.GetBaseline(node.Name))
            .IsEqualTo(0u);

        await Assert.That(baselines.GetBaseline(node.SemicolonToken))
            .IsEqualTo(0u);

        foreach (
            SyntaxNode entry
            in node.Externs
                .Cast<SyntaxNode>()
                .Concat(node.Usings)
                .Concat(node.Members)
        )
        {
            await Assert.That(baselines.GetBaseline(entry))
                .IsEqualTo(0u);

            await Assert
                .That(baselines.GetBaseline(entry.GetFirstToken()))
                .IsEqualTo(0u);
        }

        ClassDeclarationSyntax member = (ClassDeclarationSyntax)node.Members[0];

        await Assert.That(baselines.GetBaseline(member.Members[0]))
            .IsEqualTo(1u);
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

        StructuralBaselines childFirst = new();
        StructuralBaselines parentFirst = new();

        await Assert.That(childFirst.GetBaseline(node.Name))
            .IsEqualTo(1u);

        await Assert
            .That(childFirst.GetBaseline(node.Name.GetFirstToken()))
            .IsEqualTo(1u);

        await Assert.That(childFirst.GetBaseline(node))
            .IsEqualTo(0u);

        await Assert.That(parentFirst.GetBaseline(node))
            .IsEqualTo(0u);

        await Assert.That(parentFirst.GetBaseline(node.Name))
            .IsEqualTo(1u);

        await Assert
            .That(parentFirst.GetBaseline(node.SemicolonToken))
            .IsEqualTo(0u);

        await Assert.That(parentFirst.GetBaseline(node.Usings[0]))
            .IsEqualTo(0u);

        await Assert.That(parentFirst.GetBaseline(node.Members[0]))
            .IsEqualTo(0u);
    }
}

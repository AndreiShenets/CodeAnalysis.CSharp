using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.NamespaceDeclaration;

public class BaselineTests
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(node))
            .IsEqualTo(0u);

        await Assert
            .That(baselines.GetBaseline(node.NamespaceKeyword))
            .IsEqualTo(0u);

        await Assert.That(baselines.GetBaseline(node.Name))
            .IsEqualTo(0u);

        await Assert.That(baselines.GetBaseline(node.OpenBraceToken))
            .IsEqualTo(0u);

        await Assert.That(baselines.GetBaseline(node.CloseBraceToken))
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
                .IsEqualTo(1u);

            await Assert
                .That(baselines.GetBaseline(entry.GetFirstToken()))
                .IsEqualTo(1u);
        }
    }

    [Test]
    public async Task Nested_continued_name_does_not_shift_body_or_terminator_baselines()
    {
        NamespaceDeclarationSyntax outer =
            (NamespaceDeclarationSyntax)CSharpSyntaxTree
                .ParseText(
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
                )
                .GetCompilationUnitRoot()
                .Members[0];

        NamespaceDeclarationSyntax node = (NamespaceDeclarationSyntax)outer.Members[0];
        StructuralBaselines childFirst = new();
        StructuralBaselines parentFirst = new();

        await Assert.That(childFirst.GetBaseline(node.Name))
            .IsEqualTo(2u);

        await Assert.That(childFirst.GetBaseline(node))
            .IsEqualTo(1u);

        await Assert.That(parentFirst.GetBaseline(node))
            .IsEqualTo(1u);

        await Assert.That(parentFirst.GetBaseline(node.Name))
            .IsEqualTo(2u);

        await Assert
            .That(parentFirst.GetBaseline(node.OpenBraceToken))
            .IsEqualTo(1u);

        await Assert
            .That(parentFirst.GetBaseline(node.CloseBraceToken))
            .IsEqualTo(1u);

        await Assert
            .That(parentFirst.GetBaseline(node.SemicolonToken))
            .IsEqualTo(1u);

        await Assert.That(parentFirst.GetBaseline(node.Members[0]))
            .IsEqualTo(2u);
    }
}

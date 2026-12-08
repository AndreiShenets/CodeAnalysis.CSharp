using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExtensionBlockDeclaration;

public class BaselineTests
{
    [Test]
    public async Task Attached_lists_keep_section_at_declaration_continuation()
    {
        ExtensionBlockDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ExtensionBlockDeclarationSyntax>(
                """
                namespace N
                {
                    static class Extensions
                    {
                        extension<T, U>((T, U) value)
                            where T : class
                            where U : class
                        { }
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(node.ConstraintClauses[1]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(node.ConstraintClauses[0]))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(node.ParameterList))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(node.TypeParameterList))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(node))
            .IsEqualTo(2u);
    }

    [Test]
    public async Task Detached_lists_do_not_raise_section_above_declaration_continuation()
    {
        ExtensionBlockDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ExtensionBlockDeclarationSyntax>(
                """
                namespace N
                {
                    static class Extensions
                    {
                        extension // type parameters
                            <T, U> // receiver
                            ((T, U) value)
                            where T : class
                            where U : class
                        { }
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(node.ConstraintClauses[1]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(node.ConstraintClauses[0]))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(node.ParameterList))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(node.TypeParameterList))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(node))
            .IsEqualTo(2u);
    }
}

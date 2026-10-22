using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.ExtensionDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public async Task GetIndentCount_for_constraints_on_unnamed_extension_header()
    {
        TypeParameterConstraintClauseSyntax node =
            CSharpSyntaxTree.ParseFirst<TypeParameterConstraintClauseSyntax>(
                """
                static class Extensions
                {
                    extension<T>(T value)
                        where T : class
                    {
                        public bool IsPresent => value is not null;
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_section_after_detached_lists_uses_declaration_start()
    {
        TypeParameterConstraintClauseSyntax node =
            CSharpSyntaxTree.ParseFirst<TypeParameterConstraintClauseSyntax>(
                """
                namespace N
                {
                    static class Extensions
                    {
                        extension
                            <
                                T
                            >(
                                T value
                            )
                            where T : class
                        { }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.Constraints[0])).IsEqualTo(4u);
    }

    [Test]
    public async Task GetIndentCount_for_siblings_does_not_inherit_preceding_constraint_continuation()
    {
        ExtensionBlockDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ExtensionBlockDeclarationSyntax>(
                """
                static class Extensions
                {
                    extension<T, U>((T, U) value)
                        where T
                            : class,
                            new()
                        where U : class
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        foreach (TypeParameterConstraintClauseSyntax clause in node.ConstraintClauses.Reverse())
        {
            await Assert.That(walker.GetIndentCount(clause)).IsEqualTo(2u);
        }
    }
}

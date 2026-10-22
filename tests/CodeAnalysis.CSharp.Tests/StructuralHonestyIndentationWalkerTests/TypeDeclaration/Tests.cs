using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.TypeDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    [Arguments<string>("class")]
    [Arguments<string>("struct")]
    [Arguments<string>("interface")]
    [Arguments<string>("record")]
    [Arguments<string>("record struct")]
    public async Task GetIndentCount_for_constraints_after_continued_type_name(string kind)
    {
        TypeDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<TypeDeclarationSyntax>(
                $$"""
                namespace N
                {
                    [System.Obsolete]
                    public {{kind}}
                        C<T, U>
                            where T : class
                            where U : class
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.AttributeLists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
    }

    // ToDo: Colon position
    [Test]
    public async Task GetIndentCount_for_constraints_ignores_continued_base_list()
    {
        TypeDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<TypeDeclarationSyntax>(
                """
                namespace N
                {
                    public interface I<T, U> :
                        System.IDisposable
                        where T : class
                        where U : class
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[1])).IsEqualTo(2u);
    }
}

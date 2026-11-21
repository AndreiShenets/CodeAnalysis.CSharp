using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.UnionDeclaration;

public class WalkerTests
{
    [Test]
    public async Task Leading_name_aligns_interface_and_constraint_continuations()
    {
        UnionDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<UnionDeclarationSyntax>(
                """
                namespace N
                {
                    interface IMarker { }

                    [System.Obsolete]
                    public readonly union
                        U<T, V>(T, V)
                            : IMarker
                            where T : class
                            where V : class
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.BaseList!.ColonToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.BaseList)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ParameterList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.TypeParameterList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.AttributeLists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
    }

    [Test]
    public async Task Inline_name_keeps_interface_and_constraint_baselines_aligned()
    {
        UnionDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<UnionDeclarationSyntax>(
                """
                namespace N
                {
                    interface IMarker { }

                    [System.Obsolete]
                    public readonly union U<T, V>(T, V)
                        : IMarker
                        where T : class
                        where V : class
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.BaseList!.ColonToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.BaseList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ParameterList)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.TypeParameterList)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.AttributeLists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
    }
}

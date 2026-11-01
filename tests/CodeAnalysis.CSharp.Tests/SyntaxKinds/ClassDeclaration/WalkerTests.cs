using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.ClassDeclaration;

public class WalkerTests
{
    [Test]
    public async Task Leading_name_keeps_base_and_constraint_baselines_distinct()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                namespace N
                {
                    interface ISomeInterface { }

                    [System.Obsolete]
                    public class
                        C<T, U>
                        : ISomeInterface
                            where T : class
                            where U : class
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.BaseList!.ColonToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.BaseList.Types[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.AttributeLists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
    }

    [Test]
    public async Task Inline_name_keeps_base_and_constraint_baselines_aligned()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                namespace N
                {
                    interface ISomeInterface { }

                    [System.Obsolete]
                    public class C<T, U>
                        : ISomeInterface
                        where T : class
                        where U : class
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.BaseList!.ColonToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.BaseList.Types[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.AttributeLists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
    }
}

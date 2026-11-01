using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.RecordStructDeclaration;

public class WalkerTests
{
    [Test]
    public async Task Continued_name_keeps_base_and_constraint_baselines_distinct()
    {
        RecordDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<RecordDeclarationSyntax>(
                """
                namespace N
                {
                    interface IMarker { }
                    [System.Obsolete]
                    public readonly record
                        struct
                        R<T, U>(T Value)
                        : IMarker
                            where T : class
                            where U : struct
                    { }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(node.Kind()).IsEqualTo(SyntaxKind.RecordStructDeclaration);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.BaseList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ParameterList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.TypeParameterList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ClassOrStructKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.AttributeLists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
    }

    [Test]
    public async Task Inline_name_keeps_base_and_constraint_baselines_aligned()
    {
        RecordDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<RecordDeclarationSyntax>(
                """
                namespace N
                {
                    interface IMarker { }
                    [System.Obsolete]
                    readonly record struct R<T, U>(T Value)
                        : IMarker
                        where T : class
                        where U : struct;
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.BaseList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ParameterList)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.TypeParameterList)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.ClassOrStructKeyword)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.AttributeLists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
    }
}

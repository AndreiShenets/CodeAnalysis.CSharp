using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RecordDeclaration;

public class WalkerTests
{
    [Test]
    public async Task Leading_name_aligns_base_and_constraint_continuations()
    {
        PrimaryConstructorBaseTypeSyntax primaryBase =
            CSharpSyntaxTree.ParseFirst<PrimaryConstructorBaseTypeSyntax>(
                """
                namespace N
                {
                    interface IMarker { }

                    [System.Obsolete]
                    public record class
                        C<T, U>(int Value)
                            : B(Value), IMarker
                            where T : class
                            where U : class
                    { };

                    public record B(int Value);
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        RecordDeclarationSyntax node = (RecordDeclarationSyntax)primaryBase.Parent!.Parent!;

        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.BaseList!.ColonToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.BaseList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ParameterList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.TypeParameterList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ClassOrStructKeyword)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.OpenBraceToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.SemicolonToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.AttributeLists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
    }

    [Test]
    public async Task Continued_record_struct_prefix_aligns_base_and_constraint_continuations()
    {
        RecordDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<RecordDeclarationSyntax>(
                """
                namespace N
                {
                    interface IMarker { }

                    public
                        readonly
                        record
                        struct C<T, U>(int Value)
                            : IMarker
                            where T : class
                            where U : class;
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(node.Kind()).IsEqualTo(SyntaxKind.RecordStructDeclaration);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.BaseList!.ColonToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(node.BaseList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ParameterList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.TypeParameterList)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ClassOrStructKeyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Keyword)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Modifiers[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.Modifiers[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.SemicolonToken)).IsEqualTo(1u);
    }

    [Test]
    public async Task Inline_record_name_keeps_base_and_constraint_baselines_aligned()
    {
        PrimaryConstructorBaseTypeSyntax primaryBase =
            CSharpSyntaxTree.ParseFirst<PrimaryConstructorBaseTypeSyntax>(
                """
                namespace N
                {
                    interface IMarker { }

                    [System.Obsolete]
                    public record C<T, U>(int Value)
                        : B(Value), IMarker
                        where T : class
                        where U : class
                    { }

                    public record B(int Value);
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);
        RecordDeclarationSyntax node = (RecordDeclarationSyntax)primaryBase.Parent!.Parent!;

        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[1])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.ConstraintClauses[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.BaseList!.ColonToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(node.BaseList)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.ParameterList!)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.TypeParameterList!)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.Identifier)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node.AttributeLists[0])).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(1u);
    }
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RecordDeclaration;

public class BaselineTests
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

        StructuralBaselines baselines = new();
        RecordDeclarationSyntax node = (RecordDeclarationSyntax)primaryBase.Parent!.Parent!;

        await Assert
            .That(baselines.GetBaseline(node.ConstraintClauses[1]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(node.ConstraintClauses[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(node.BaseList!.ColonToken))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(node.BaseList))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(node.ParameterList))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(node.TypeParameterList))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(node.Identifier))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(node.ClassOrStructKeyword))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(node.OpenBraceToken))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(node.SemicolonToken))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(node.AttributeLists[0]))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(node))
            .IsEqualTo(1u);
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

        StructuralBaselines baselines = new();

        await Assert.That(node.Kind())
            .IsEqualTo(SyntaxKind.RecordStructDeclaration);

        await Assert
            .That(baselines.GetBaseline(node.ConstraintClauses[1]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(node.ConstraintClauses[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(node.BaseList!.ColonToken))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(node.BaseList))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(node.ParameterList))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(node.TypeParameterList))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(node.Identifier))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(node.ClassOrStructKeyword))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(node.Keyword))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(node.Modifiers[1]))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(node.Modifiers[0]))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(node.SemicolonToken))
            .IsEqualTo(1u);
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

        StructuralBaselines baselines = new();
        RecordDeclarationSyntax node = (RecordDeclarationSyntax)primaryBase.Parent!.Parent!;

        await Assert
            .That(baselines.GetBaseline(node.ConstraintClauses[1]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(node.ConstraintClauses[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(node.BaseList!.ColonToken))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(node.BaseList))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(node.ParameterList!))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(node.TypeParameterList!))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(node.Identifier))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(node.AttributeLists[0]))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(node))
            .IsEqualTo(1u);
    }
}

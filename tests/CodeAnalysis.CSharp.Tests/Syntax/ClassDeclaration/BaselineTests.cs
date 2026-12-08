using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ClassDeclaration;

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
                    interface ISomeInterface { }

                    [System.Obsolete]
                    public class
                        C<T, U>(int value)
                            : B(value), ISomeInterface
                            where T : class
                            where U : class
                    { }

                    public class B(int value);
                }
                """
            );

        StructuralBaselines baselines = new();
        ClassDeclarationSyntax node = (ClassDeclarationSyntax)primaryBase.Parent!.Parent!;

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

        await Assert.That(baselines.GetBaseline(node.ParameterList!))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(node.TypeParameterList!))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(node.Identifier))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(node.AttributeLists[0]))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(node))
            .IsEqualTo(1u);
    }

    [Test]
    public async Task Inline_name_keeps_base_and_constraint_baselines_aligned()
    {
        PrimaryConstructorBaseTypeSyntax primaryBase =
            CSharpSyntaxTree.ParseFirst<PrimaryConstructorBaseTypeSyntax>(
                """
                namespace N
                {
                    interface ISomeInterface { }

                    [System.Obsolete]
                    public class C<T, U>(int value)
                        : B(value), ISomeInterface
                        where T : class
                        where U : class
                    { }

                    public class B(int value);
                }
                """
            );

        StructuralBaselines baselines = new();
        ClassDeclarationSyntax node = (ClassDeclarationSyntax)primaryBase.Parent!.Parent!;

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

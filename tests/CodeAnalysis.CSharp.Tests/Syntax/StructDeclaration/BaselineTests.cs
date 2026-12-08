using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.StructDeclaration;

public class BaselineTests
{
    [Test]
    public async Task Leading_name_aligns_interface_and_constraint_continuations()
    {
        StructDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<StructDeclarationSyntax>(
                """
                namespace N
                {
                    interface IMarker { }

                    [System.Obsolete]
                    public readonly ref struct
                        S<T, U>(int value)
                            : IMarker
                            where T : class
                            where U : class
                    { }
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
            .That(baselines.GetBaseline(node.AttributeLists[0]))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(node))
            .IsEqualTo(1u);
    }

    [Test]
    public async Task Inline_name_keeps_interface_and_constraint_baselines_aligned()
    {
        StructDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<StructDeclarationSyntax>(
                """
                namespace N
                {
                    interface IMarker { }

                    [System.Obsolete]
                    public readonly struct S<T, U>(int value)
                        : IMarker
                        where T : class
                        where U : class
                    { }
                }
                """
            );

        StructuralBaselines baselines = new();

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

        await Assert.That(baselines.GetBaseline(node.ParameterList))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(node.TypeParameterList))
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

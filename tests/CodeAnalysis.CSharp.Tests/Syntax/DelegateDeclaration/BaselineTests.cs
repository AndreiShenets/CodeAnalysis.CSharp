using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.DelegateDeclaration;

public class BaselineTests
{
    [Test]
    public async Task GetIndentCount_for_constraints_after_continued_delegate_name()
    {
        DelegateDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<DelegateDeclarationSyntax>(
                """
                namespace N
                {
                    [System.Obsolete]
                    public
                        delegate void
                        D<T, U>
                        (T first, U second)
                            where T : class
                            where U : class;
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
            .That(baselines.GetBaseline(node.AttributeLists[0]))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(node))
            .IsEqualTo(1u);
    }
}

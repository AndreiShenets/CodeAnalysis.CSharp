using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ObjectCreationExpression;

public class BaselineTests
{
    [Test]
    public async Task Separated_type_opener_and_initializer_use_creation_relative_levels()
    {
        ObjectCreationExpressionSyntax creation =
            CSharpSyntaxTree.ParseFirst<ObjectCreationExpressionSyntax>(
                """
                class P
                {
                    public P(int a) { }

                    public int A { get; set; }
                }

                class C
                {
                    object value =
                        new // keep
                P // keep
                (1)
                { A = 2 };
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(creation))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(creation.Type))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(creation.ArgumentList))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(creation.Initializer))
            .IsEqualTo(2u);
    }
}

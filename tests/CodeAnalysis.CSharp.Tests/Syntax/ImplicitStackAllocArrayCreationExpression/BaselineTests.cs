using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ImplicitStackAllocArrayCreationExpression;

public class BaselineTests
{
    [Test]
    public async Task Separated_initializer_uses_stackalloc_baseline()
    {
        ImplicitStackAllocArrayCreationExpressionSyntax creation =
            CSharpSyntaxTree.ParseFirst<ImplicitStackAllocArrayCreationExpressionSyntax>(
                """
                class C
                {
                    void M()
                    {
                        System.Span<int> value =
                            stackalloc[]
                                {
                        1
                                };
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(creation))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(creation.Initializer))
            .IsEqualTo(3u);
    }

    [Test]
    public async Task Separated_opener_uses_stackalloc_continuation()
    {
        ImplicitStackAllocArrayCreationExpressionSyntax creation =
            CSharpSyntaxTree.ParseFirst<ImplicitStackAllocArrayCreationExpressionSyntax>(
                """
                class C
                {
                    void M()
                    {
                        System.Span<int> value =
                            stackalloc // keep
                [] { 1 };
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(creation))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(creation.OpenBracketToken))
            .IsEqualTo(4u);
    }

    [Test]
    public async Task Separated_closer_uses_stackalloc_baseline()
    {
        ImplicitStackAllocArrayCreationExpressionSyntax creation =
            CSharpSyntaxTree.ParseFirst<ImplicitStackAllocArrayCreationExpressionSyntax>(
                """
                class C
                {
                    void M()
                    {
                        System.Span<int> value =
                            stackalloc[ // keep
                ] { 1 };
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(creation))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(creation.CloseBracketToken))
            .IsEqualTo(3u);
    }
}

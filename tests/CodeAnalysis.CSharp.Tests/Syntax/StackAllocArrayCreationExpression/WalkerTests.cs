using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.StackAllocArrayCreationExpression;

public class WalkerTests
{
    [Test]
    public async Task Separated_initializer_uses_stackalloc_baseline()
    {
        StackAllocArrayCreationExpressionSyntax creation =
            CSharpSyntaxTree.ParseFirst<StackAllocArrayCreationExpressionSyntax>(
                """
                class C
                {
                    void M()
                    {
                        System.Span<int> value =
                            stackalloc int[]
                                {
                        1
                                };
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(creation)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(creation.Initializer)).IsEqualTo(3u);
    }

    [Test]
    public async Task Separated_type_uses_stackalloc_continuation()
    {
        StackAllocArrayCreationExpressionSyntax creation =
            CSharpSyntaxTree.ParseFirst<StackAllocArrayCreationExpressionSyntax>(
                """
                class C
                {
                    void M()
                    {
                        System.Span<int> value =
                            stackalloc // keep
                int[3];
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(creation)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(creation.Type)).IsEqualTo(4u);
    }
}

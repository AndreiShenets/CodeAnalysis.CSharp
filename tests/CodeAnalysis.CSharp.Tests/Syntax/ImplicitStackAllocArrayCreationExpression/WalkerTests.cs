using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ImplicitStackAllocArrayCreationExpression;

public class WalkerTests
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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(creation)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(creation.Initializer)).IsEqualTo(3u);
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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(creation)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(creation.OpenBracketToken)).IsEqualTo(4u);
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

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(creation)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(creation.CloseBracketToken)).IsEqualTo(3u);
    }
}

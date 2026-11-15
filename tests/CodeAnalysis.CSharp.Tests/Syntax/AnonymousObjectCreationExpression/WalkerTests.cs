using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AnonymousObjectCreationExpression;

public class WalkerTests
{
    [Test]
    public async Task Braces_use_creation_baseline_while_members_and_commas_use_one_more_level()
    {
        AnonymousObjectCreationExpressionSyntax creation =
            CSharpSyntaxTree.ParseFirst<AnonymousObjectCreationExpressionSyntax>(
                """
                class C
                {
                    object value =
                        new
                            {
                First = 1
                ,
                Second = 2
                            };
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(creation)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(creation.OpenBraceToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(creation.Initializers[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(creation.Initializers.GetSeparator(0))).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(creation.Initializers[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(creation.CloseBraceToken)).IsEqualTo(2u);
    }
}

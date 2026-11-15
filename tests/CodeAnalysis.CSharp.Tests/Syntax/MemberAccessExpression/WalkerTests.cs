using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.MemberAccessExpression;

public class WalkerTests
{
    [Test]
    public async Task Separated_hops_use_chain_start_level_plus_one_and_separated_name_continues_its_dot_line()
    {
        MemberAccessExpressionSyntax[] accesses =
            CSharpSyntaxTree.ParseText(
                    """
                    class C
                    {
                        void M()
                        {
                            var value =
                                items.FilterBy(value)
                                          .OrderBy(value)
                              .ThenBy(value)
                                    . // keep
                                 Name;
                        }
                    }
                    """
                )
                .GetRoot()
                .DescendantNodes()
                .OfType<MemberAccessExpressionSyntax>()
                .ToArray();

        MemberAccessExpressionSyntax filterBy = accesses.Single(access => access.Name.Identifier.Text == "FilterBy");
        MemberAccessExpressionSyntax orderBy = accesses.Single(access => access.Name.Identifier.Text == "OrderBy");
        MemberAccessExpressionSyntax thenBy = accesses.Single(access => access.Name.Identifier.Text == "ThenBy");
        MemberAccessExpressionSyntax name = accesses.Single(access => access.Name.Identifier.Text == "Name");

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(filterBy.OperatorToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(orderBy.OperatorToken)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(thenBy.OperatorToken)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(name.OperatorToken)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(name.Name)).IsEqualTo(5u);
    }

    [Test]
    public async Task Return_chain_hops_continue_the_statement_line()
    {
        MemberAccessExpressionSyntax access =
            CSharpSyntaxTree.ParseFirst<MemberAccessExpressionSyntax>(
                """
                class C
                {
                    C M(C items)
                    {
                        return items
                    .Sorted;
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(access.OperatorToken)).IsEqualTo(3u);
    }
}

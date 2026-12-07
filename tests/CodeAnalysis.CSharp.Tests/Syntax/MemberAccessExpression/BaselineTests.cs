using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.MemberAccessExpression;

public class BaselineTests
{
    [Test]
    public async Task Separated_hops_use_chain_start_level_plus_one_and_separated_name_keeps_its_dot_level()
    {
        MemberAccessExpressionSyntax[] accesses =
            CSharpSyntaxTree
                .ParseText(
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

        MemberAccessExpressionSyntax filterBy =
            accesses.Single(
                access =>
                    access.Name
                        .Identifier
                        .Text
                    == "FilterBy"
            );

        MemberAccessExpressionSyntax orderBy =
            accesses.Single(
                access =>
                    access.Name
                        .Identifier
                        .Text
                    == "OrderBy"
            );

        MemberAccessExpressionSyntax thenBy =
            accesses.Single(
                access =>
                    access.Name
                        .Identifier
                        .Text
                    == "ThenBy"
            );

        MemberAccessExpressionSyntax name =
            accesses.Single(
                access =>
                    access.Name
                        .Identifier
                        .Text
                    == "Name"
            );

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(filterBy.OperatorToken))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(orderBy.OperatorToken))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(thenBy.OperatorToken)).IsEqualTo(4u);
        await Assert.That(baselines.GetBaseline(name.OperatorToken)).IsEqualTo(4u);
        await Assert.That(baselines.GetBaseline(name.Name)).IsEqualTo(4u);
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(access.OperatorToken)).IsEqualTo(3u);
    }
}

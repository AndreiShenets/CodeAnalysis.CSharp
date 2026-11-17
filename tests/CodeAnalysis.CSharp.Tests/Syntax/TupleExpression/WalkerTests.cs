using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TupleExpression;

public class WalkerTests
{
    [Test]
    public async Task Parentheses_use_value_baseline_while_elements_and_commas_use_one_more_level()
    {
        TupleExpressionSyntax tuple =
            CSharpSyntaxTree.ParseFirst<TupleExpressionSyntax>(
                """
                class C
                {
                    (int, int) values =
                        (
                first: 1
                ,
                second: 2
                            );
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(tuple)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(tuple.OpenParenToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(tuple.Arguments[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(tuple.Arguments.GetSeparator(0))).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(tuple.Arguments[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(tuple.CloseParenToken)).IsEqualTo(2u);
    }

    [Test]
    public async Task Inline_return_tuple_uses_statement_baseline()
    {
        TupleExpressionSyntax tuple =
            CSharpSyntaxTree.ParseFirst<TupleExpressionSyntax>(
                """
                class C
                {
                    (int, int) M()
                    {
                        return (
                1,
                2
                );
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(tuple)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(tuple.Arguments[0])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(tuple.Arguments[1])).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(tuple.CloseParenToken)).IsEqualTo(2u);
    }
}

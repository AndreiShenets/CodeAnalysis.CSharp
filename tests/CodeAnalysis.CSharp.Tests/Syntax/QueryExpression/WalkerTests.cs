using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.QueryExpression;

public class WalkerTests
{
    [Test]
    public async Task Line_leading_query_body_and_continuation_body_use_query_baseline()
    {
        QueryExpressionSyntax query =
            CSharpSyntaxTree.ParseFirst<QueryExpressionSyntax>(
                """
                using System.Linq;

                class C
                {
                    void M(int[] items)
                    {
                        var groups =
                            from item in items
                            group item by item
                            into g
                            select g;
                    }
                }
                """
            );

        QueryContinuationSyntax continuation = query.Body.Continuation!;

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(query)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(query.Body)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(continuation)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(continuation.Body)).IsEqualTo(3u);
    }

    [Test]
    public async Task Inline_query_after_return_body_uses_statement_baseline_plus_one()
    {
        QueryExpressionSyntax query =
            CSharpSyntaxTree.ParseFirst<QueryExpressionSyntax>(
                """
                using System.Collections.Generic;
                using System.Linq;

                class C
                {
                    IEnumerable<int> M(int[] items)
                    {
                        return from item in items
                            where item > 0
                            select item;
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(query)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(query.Body)).IsEqualTo(3u);
    }
}

using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CatchFilterClause;

public class WalkerTests
{
    [Test]
    public async Task Separated_expression_and_close_paren_use_filter_relative_levels()
    {
        CatchFilterClauseSyntax filter =
            CSharpSyntaxTree.ParseFirst<CatchFilterClauseSyntax>(
                """
                class C
                {
                    void M(bool a)
                    {
                        try
                        { }
                        catch (System.Exception)
                            when (
                                a
                            )
                        { }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(filter)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(filter.FilterExpression)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(filter.CloseParenToken)).IsEqualTo(3u);
    }

    [Test]
    public async Task Guarded_open_paren_uses_filter_baseline_plus_one_parentheses()
    {
        CatchFilterClauseSyntax filter =
            CSharpSyntaxTree.ParseFirst<CatchFilterClauseSyntax>(
                """
                class C
                {
                    void M(bool a)
                    {
                        try
                        { }
                        catch (System.Exception)
                            when // keep
                                (
                                    a
                                )
                        { }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(filter.OpenParenToken)).IsEqualTo(4u);
        await Assert.That(walker.GetIndentCount(filter.FilterExpression)).IsEqualTo(5u);
        await Assert.That(walker.GetIndentCount(filter.CloseParenToken)).IsEqualTo(4u);
    }
}

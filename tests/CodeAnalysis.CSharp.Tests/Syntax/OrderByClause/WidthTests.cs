using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.OrderByClause;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(OrderByClauseSyntax),
        typeof(QueryBodySyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_syntax_width_over_fifty_chops_while_exactly_fifty_stays_inline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var fifty =
                        from item in items
                        orderby item % 2, item % 3 descending, item % 1000
                        select item;

                    var fiftyOne =
                        from item in items
                        ↓orderby item % 2, item % 3 descending, item % 10000↑
                        select item;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var fifty =
                        from item in items
                        orderby item % 2, item % 3 descending, item % 1000
                        select item;

                    var fiftyOne =
                        from item in items
                        orderby
                            item % 2,
                            item % 3 descending,
                            item % 10000
                        select item;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(OrderByClauseSyntax),
        typeof(QueryBodySyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Multiple,
        MaxLineLength = 40
    )]
    public Task Fix_over_width_chops_orderings_below_orderby() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                using System.Linq;

                class C
                {
                    void M(int[] items)
                    {
                        var sorted =
                            from item in items
                            ↓orderby item % 2, item descending↑
                            select item;
                    }
                }
                """,
                """
                using System.Linq;

                class C
                {
                    void M(int[] items)
                    {
                        var sorted =
                            from item in items
                            orderby
                                item % 2,
                                item descending
                            select item;
                    }
                }
                """
            );
}

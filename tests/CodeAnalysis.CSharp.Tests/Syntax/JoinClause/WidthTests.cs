using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.JoinClause;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(JoinClauseSyntax),
        typeof(QueryBodySyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Multiple,
        MaxLineLength = 60
    )]
    public Task Fix_over_width_puts_on_and_into_on_own_lines_together() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                using System.Linq;

                class C
                {
                    void M(int[] items)
                    {
                        var grouped =
                            from item in items
                            ↓join match in items on item equals match into matches↑
                            select matches;
                    }
                }
                """,
                """
                using System.Linq;

                class C
                {
                    void M(int[] items)
                    {
                        var grouped =
                            from item in items
                            join match in items
                                on item equals match
                                into matches
                            select matches;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(JoinClauseSyntax),
        typeof(QueryBodySyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        Items = ItemCount.Multiple,
        MaxLineLength = 50
    )]
    public Task Fix_still_over_width_on_line_moves_equals_below_on_while_fitting_join_line_keeps_in() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                using System.Linq;

                class C
                {
                    void M(int[] customerIds, int[] orderHistory)
                    {
                        var joined =
                            from customer in customerIds
                            ↓join order in orderHistory
                                on customer + 1000 equals order + 100↑
                            select order;
                    }
                }
                """,
                """
                using System.Linq;

                class C
                {
                    void M(int[] customerIds, int[] orderHistory)
                    {
                        var joined =
                            from customer in customerIds
                            join order in orderHistory
                                on customer + 1000
                                    equals order + 100
                            select order;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(JoinClauseSyntax),
        typeof(QueryBodySyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        Items = ItemCount.Multiple,
        MaxLineLength = 40
    )]
    public Task Fix_over_width_join_line_moves_in_part_last() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                using System.Linq;

                class C
                {
                    void M(
                        int[] items,
                        int[] customerOrderHistory
                    )
                    {
                        var joined =
                            from item in items
                            ↓join order in customerOrderHistory
                                on item
                                    equals order↑
                            select order;
                    }
                }
                """,
                """
                using System.Linq;

                class C
                {
                    void M(
                        int[] items,
                        int[] customerOrderHistory
                    )
                    {
                        var joined =
                            from item in items
                            join order
                                in customerOrderHistory
                                on item
                                    equals order
                            select order;
                    }
                }
                """
            );
}

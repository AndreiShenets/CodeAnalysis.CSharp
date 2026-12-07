using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.JoinClause;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(JoinClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 50
        )
    ]
    public Task Fix_still_over_width_on_line_moves_equals_below_on_while_fitting_join_line_keeps_in() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
    [
        TestArea(
            typeof(JoinClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 40
        )
    ]
    public Task Fix_over_width_join_line_moves_in_part_last() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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

    [Test]
    [
        TestArea(
            typeof(JoinClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            MaxLineLength = 30
        )
    ]
    public Task No_diagnostic_for_chopped_equals_operand_after_multiline_on_key() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                using System.Linq;

                class C
                {
                    void M(int[] a, int[] b)
                    {
                        var q =
                            from x in a
                            join y in b
                                on x
                                    + 1
                                    equals
                                        y
                                        + 2
                            select y;
                    }
                }
                """
            );
}

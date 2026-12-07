using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Ordering;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(OrderingSyntax),
            typeof(OrderByClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.At,
            Items = ItemCount.Single,
            MaxLineLength = 40
        )
    ]
    public Task No_diagnostic_for_inline_direction_at_exact_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                using System.Linq;

                class Customer
                {
                    public int Date;
                }

                class C
                {
                    void M(Customer[] customers)
                    {
                        var recent =
                            from customer in customers
                            orderby
                                customer.Date descending
                            select customer;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(OrderingSyntax),
            typeof(OrderByClauseSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 40
        )
    ]
    public Task Fix_over_width_after_chop_moves_direction_one_level_past_ordering() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                using System.Linq;

                class Customer
                {
                    public int LastVisitDate;
                }

                class C
                {
                    void M(Customer[] customers)
                    {
                        var recent =
                            from customer in customers
                            ↓orderby customer.LastVisitDate descending↑
                            select customer;
                    }
                }
                """,
                """
                using System.Linq;

                class Customer
                {
                    public int LastVisitDate;
                }

                class C
                {
                    void M(Customer[] customers)
                    {
                        var recent =
                            from customer in customers
                            orderby
                                customer.LastVisitDate
                                    descending
                            select customer;
                    }
                }
                """
            );
}

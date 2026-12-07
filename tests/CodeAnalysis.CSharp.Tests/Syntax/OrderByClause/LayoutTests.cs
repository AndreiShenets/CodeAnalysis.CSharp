using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.OrderByClause;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(OrderByClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_and_chopped_orderings() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var inline =
                        from item in items
                        orderby item % 2, item descending
                        select item;

                    var chopped =
                        from item in items
                        orderby
                            item % 2,
                            item descending
                        select item;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(OrderByClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_authored_break_puts_every_ordering_on_its_own_line_below_orderby() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var sorted =
                        from item in items
                        ↓orderby item % 2, item % 3,
                            item descending↑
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
                            item % 3,
                            item descending
                        select item;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(OrderByClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_chopped_orderings_use_orderby_line_baseline_plus_one_and_remove_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var sorted =
                        from item in items
                        ↓orderby

                        item % 2,
                                item descending↑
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

    [Test]
    [
        TestArea(
            typeof(OrderByClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_orderby_and_ordering_separators() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var query =
                        from @item in items
                        ↓orderby@item,-@item↑
                        select @item;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var query =
                        from @item in items
                        orderby @item, -@item
                        select @item;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(OrderByClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_orderby_and_ordering_separators() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var query =
                        from @item in items
                        ↓orderby	 @item  ,  -@item↑
                        select @item;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var query =
                        from @item in items
                        orderby @item, -@item
                        select @item;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(OrderByClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_ordering_chops_orderby_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                object M(int[] xs) =>
                    from x in xs
                    ↓orderby x
                        ascending, x descending↑
                    select x;
            }
            """,
            """
            using System.Linq;

            class C
            {
                object M(int[] xs) =>
                    from x in xs
                    orderby
                        x
                            ascending,
                        x descending
                    select x;
            }
            """
        );
}

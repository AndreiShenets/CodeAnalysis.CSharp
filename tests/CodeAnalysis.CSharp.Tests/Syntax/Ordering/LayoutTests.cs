using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Ordering;

public class LayoutTests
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
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_and_authored_separated_directions() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var sorted =
                        from item in items
                        orderby item ascending
                        orderby item
                            descending
                        select item;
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
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_separated_direction_uses_ordering_line_baseline_plus_one_and_removes_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var sorted =
                        from item in items
                        orderby ↓item

                        descending↑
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
                        orderby item
                            descending
                        select item;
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
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_before_ascending_and_descending_directions() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var query =
                        from item in items
                        orderby ↓(item)ascending↑, ↓(item % 2)descending↑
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
                    var query =
                        from item in items
                        orderby (item) ascending, (item % 2) descending
                        select item;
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
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_before_ascending_and_descending_directions() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var query =
                        from item in items
                        orderby ↓(item)	 ascending↑, ↓(item % 2)  descending↑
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
                    var query =
                        from item in items
                        orderby (item) ascending, (item % 2) descending
                        select item;
                }
            }
            """
        );
}

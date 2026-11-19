using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.QueryExpression;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(QueryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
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
                        from item in items where item > 0 select item * 10;

                    var fiftyOne =
                        ↓from item in items where item > 0 select item * 100↑;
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
                        from item in items where item > 0 select item * 10;

                    var fiftyOne =
                        from item in items
                        where item > 0
                        select item * 100;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(QueryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 43
    )]
    public Task No_diagnostic_for_full_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(43)
            .VerifyAsync(
                """
                using System.Linq;

                class C
                {
                    void M(int[] items)
                    {
                        var all =
                            from item in items select item;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(QueryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 42
    )]
    public Task Fix_over_width_chops_whole_query() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                using System.Linq;

                class C
                {
                    void M(int[] items)
                    {
                        var all =
                            ↓from item in items select item↑;
                    }
                }
                """,
                """
                using System.Linq;

                class C
                {
                    void M(int[] items)
                    {
                        var all =
                            from item in items
                            select item;
                    }
                }
                """
            );
}

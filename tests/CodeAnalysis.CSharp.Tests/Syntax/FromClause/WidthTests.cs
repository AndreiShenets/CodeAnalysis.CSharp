using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FromClause;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(FromClauseSyntax),
            typeof(QueryExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 40
        )
    ]
    public Task No_diagnostic_for_full_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                using System.Linq;

                class C
                {
                    void M(int[] pendingItems)
                    {
                        var all =
                            from element in pendingItems
                            select element;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FromClauseSyntax),
            typeof(QueryExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 39
        )
    ]
    public Task Fix_over_width_moves_in_part_below_from() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(39)
            .VerifyAsync(
                """
                using System.Linq;

                class C
                {
                    void M(int[] pendingItems)
                    {
                        var all =
                            ↓from element in pendingItems↑
                            select element;
                    }
                }
                """,
                """
                using System.Linq;

                class C
                {
                    void M(int[] pendingItems)
                    {
                        var all =
                            from element
                                in pendingItems
                            select element;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ImplicitArrayCreationExpressionSyntax),
            typeof(FromClauseSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 36,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_moved_implicit_array_source_places_braces_at_array_level_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                using System.Linq;

                class C
                {
                    void M()
                    {
                        var q ↓= from x in new[] { 100, 200 } select x↑;
                    }
                }
                """,
                """
                using System.Linq;

                class C
                {
                    void M()
                    {
                        var q =
                            from x
                                in
                                    new[]
                                    {
                                        100,
                                        200
                                    }
                            select x;
                    }
                }
                """
            );
}

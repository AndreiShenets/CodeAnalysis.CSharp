using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TupleExpression;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(TupleExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_three_entries_and_exactly_fifty_characters() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                (long, long, long) exactlyFifty =
                    (1000000000000000, 2000000000000000, 300000000000);

                (int, int, int) threeEntries =
                    (1, 2, 3);
            }
            """
        );

    [Test]
    [TestArea(
        typeof(TupleExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Below,
        Items = ItemCount.Multiple
    )]
    public Task Fix_four_short_entries_expand_below_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                (int, int, int, int) values =
                    ↓(1, 2, 3, 4)↑;
            }
            """,
            """
            class C
            {
                (int, int, int, int) values =
                    (
                        1,
                        2,
                        3,
                        4
                    );
            }
            """
        );

    [Test]
    [TestArea(
        typeof(TupleExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Below,
        Items = ItemCount.Multiple
    )]
    public Task Fix_three_entries_at_fifty_one_characters_expand_below_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                (long, long, long) values =
                    ↓(1000000000000000, 2000000000000000, 3000000000000)↑;
            }
            """,
            """
            class C
            {
                (long, long, long) values =
                    (
                        1000000000000000,
                        2000000000000000,
                        3000000000000
                    );
            }
            """
        );

    [Test]
    [TestArea(
        typeof(TupleExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 21,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_compact_tuple_at_maximum_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(21)
            .VerifyAsync(
                """
                class C
                {
                    object values =
                        (10, 20, 30);
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TupleExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 20,
        Items = ItemCount.Multiple
    )]
    public Task Fix_overlong_compact_tuple_expands_in_one_step() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    object values =
                        ↓(10, 20, 30)↑;
                }
                """,
                """
                class C
                {
                    object values =
                        (
                            10,
                            20,
                            30
                        );
                }
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InitializerExpression;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(InitializerExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_combined_count_and_length_threshold_boundaries() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int[] exactlyFifty =
                    { 10000, 20000, 30000, 40000, 50000, 60000, 7000 };

                long[] threeLongEntries =
                    { 1000000000000000, 2000000000000000, 3000000000000000 };

                int[] manyShortEntries =
                    { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14 };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(InitializerExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Below,
        Items = ItemCount.Multiple
    )]
    public Task Fix_seven_entries_at_fifty_one_characters_expand_below_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[] values =
                    ↓{ 10000, 20000, 30000, 40000, 50000, 60000, 70000 }↑;
            }
            """,
            """
            class C
            {
                int[] values =
                    {
                        10000,
                        20000,
                        30000,
                        40000,
                        50000,
                        60000,
                        70000
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(InitializerExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 23,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_compact_body_at_maximum_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(23)
            .VerifyAsync(
                """
                class C
                {
                    int[] values =
                        { 10, 20, 30 };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(InitializerExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 22,
        Items = ItemCount.Multiple
    )]
    public Task Fix_overlong_compact_body_expands_in_one_step() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(22)
            .VerifyAsync(
                """
                class C
                {
                    int[] values =
                        ↓{ 10, 20, 30 }↑;
                }
                """,
                """
                class C
                {
                    int[] values =
                        {
                            10,
                            20,
                            30
                        };
                }
                """
            );
}

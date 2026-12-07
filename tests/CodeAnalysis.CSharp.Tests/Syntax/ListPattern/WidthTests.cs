using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ListPattern;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(ListPatternSyntax),
            typeof(SwitchExpressionArmSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_fifty_characters_without_count_threshold() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                string M(int[] values) =>
                    values switch
                    {
                        [1000000000, 2000000000, 300000000, 400000000, 50] => "fifty",
                        [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12] => "many short entries",
                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ListPatternSyntax),
            typeof(SwitchExpressionArmSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_fifty_one_characters_expand_below_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int[] values) =>
                    values switch
                    {
                        ↓[1000000000, 2000000000, 300000000, 400000000, 500] => "a"↑,

                        _ => "b"
                    };
            }
            """,
            """
            class C
            {
                string M(int[] values) =>
                    values switch
                    {
                        [
                            1000000000,
                            2000000000,
                            300000000,
                            400000000,
                            500
                        ]
                            => "a",

                        _ => "b"
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ListPatternSyntax),
            typeof(SwitchExpressionArmSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 28,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_list_at_maximum_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                class C
                {
                    string M(int[] v) =>
                        v switch
                        {
                            [10, 20] => "a",
                            _ => "b"
                        };
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ListPatternSyntax),
            typeof(SwitchExpressionArmSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 21,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_list_still_overlong_after_arm_moves_arrow_expands() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(21)
            .VerifyAsync(
                """
                class C
                {
                    public int[] v;

                    string M() =>
                        v switch
                        {
                            ↓[100, 200] => "a"↑,

                            _ => "b"
                        };
                }
                """,
                """
                class C
                {
                    public int[] v;

                    string M() =>
                        v switch
                        {
                            [
                                100,
                                200
                            ]
                                => "a",

                            _ => "b"
                        };
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ListPatternSyntax),
            typeof(IsPatternExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_overwidth_list_pattern_with_separated_slice_designation_reaches_stable_layout_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int[] items)
                {
                    bool matchesTheExpectedShapeOfTheIncomingItemsArray ↓= items is [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, ..
                        var rest]↑;
                }
            }
            """,
            """
            class C
            {
                void M(int[] items)
                {
                    bool matchesTheExpectedShapeOfTheIncomingItemsArray =
                        items
                            is [
                                1,
                                2,
                                3,
                                4,
                                5,
                                6,
                                7,
                                8,
                                9,
                                10,
                                11,
                                12,
                                13,
                                .. var rest
                            ];
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ListPatternSyntax),
            typeof(IsPatternExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joinable_slice_designation_break_matches_single_line_layout() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    bool M(int[] items)
                    {
                        bool a ↓= items is [1, ..
                            var rest]↑;

                        return a;
                    }
                }
                """,
                """
                class C
                {
                    bool M(int[] items)
                    {
                        bool a =
                            items is [1, .. var rest];

                        return a;
                    }
                }
                """
            );
}

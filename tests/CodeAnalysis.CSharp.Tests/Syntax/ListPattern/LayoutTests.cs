using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ListPattern;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ListPatternSyntax),
            typeof(SwitchExpressionArmSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_empty_designated_and_canonical_multiline_lists() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                string M(int[] values) =>
                    values switch
                    {
                        [] => "empty",
                        [0] => "compact",
                        [1, 1] => "spaced",
                        [2, .. var rest] => "slice",
                        [3, ..] items => "designated",

                        [
                            4,
                            5,
                        ]
                            => "trailing comma",

                        [
                            6,
                            .. var tail
                        ] list
                            => "chopped and designated",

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
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_multiline_list_chops_joins_commas_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int[] values) =>
                    values switch
                    {
                        ↓[1,

                            2
                        , .. var rest]↑
                            => "a",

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
                            1,
                            2,
                            .. var rest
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
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_trailing_comma_is_kept_and_closer_comment_uses_entry_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int[] values) =>
                    values switch
                    {
                        ↓[
                            1,
                            2,
                        // last
                        ]↑
                            => "a",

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
                            1,
                            2,
                            // last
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
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine,
            ExplicitUniqueAttribute = "Separated designation"
        )
    ]
    public Task Fix_separated_designation_uses_pattern_baseline_plus_one_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int[] values) =>
                    values switch
                    {
                        ↓[1, 2]

                        items↑
                            => "a",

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
                        [1, 2]
                            items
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
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_list_delimiters_commas_and_designation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(int[] values) => values is ↓[1,2]items↑;
                bool N(int[] values) => values is [];
            }
            """,
            """
            class C
            {
                bool M(int[] values) => values is [1, 2] items;
                bool N(int[] values) => values is [];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ListPatternSyntax),
            typeof(IsPatternExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_list_delimiters_commas_and_designation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(int[] values) => values is ↓[ 1 ,  2	]  items↑;
                bool N(int[] values) => values is ↓[  ]↑;
                bool P(int[] values) => values is ↓[ 3  ,  ]↑;
            }
            """,
            """
            class C
            {
                bool M(int[] values) => values is [1, 2] items;
                bool N(int[] values) => values is [];
                bool P(int[] values) => values is [3,];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ListPatternSyntax),
            typeof(IsPatternExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_nested_pattern_with_separated_designation_expands_outer_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(int[][] x) =>
                    x is ↓[[1, 2]
                        row, [3, 4]]↑;
            }
            """,
            """
            class C
            {
                bool M(int[][] x) =>
                    x is [
                        [1, 2]
                            row,
                        [3, 4]
                    ];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ListPatternSyntax),
            typeof(ArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_entry_break_keeps_pattern_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[] a = [1];

                void Use(bool x) { }

                void M()
                {
                    Use(a is [↓-
                        1↑]);
                }
            }
            """,
            """
            class C
            {
                int[] a = [1];

                void Use(bool x) { }

                void M()
                {
                    Use(a is [-1]);
                }
            }
            """
        );
}

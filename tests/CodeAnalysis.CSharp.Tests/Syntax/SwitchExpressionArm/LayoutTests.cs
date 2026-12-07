using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SwitchExpressionArm;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(SwitchExpressionArmSyntax),
            typeof(SwitchExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_and_authored_arm_layouts_at_arm_relative_levels() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                static string Describe(int n) => "";

                string M(int x) =>
                    x switch
                    {
                        0 => "zero",

                        1 =>
                            "one",

                        2
                            => "two",

                        int n
                            when n > 99
                            => "big",

                        > 2
                        and < 9
                            => "small",

                        > 9
                        and < 99
                            when x > 50
                            => "upper",

                        int n
                            when
                                n < 0
                                || n > -9
                            => Describe(n),

                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchExpressionArmSyntax),
            typeof(SwitchExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_trailing_arrow_result_uses_arm_level_plus_one_removing_gaps_without_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        ↓1 =>


                "one"↑,

                        _ => "other"
                    };
            }
            """,
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        1 =>
                            "one",

                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchExpressionArmSyntax),
            typeof(SwitchExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_leading_arrow_joins_separated_result_while_guarded_result_uses_two_levels() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        ↓1
                            =>

                            "one"↑,

                        ↓2
                            => // two
                            "two"↑,

                        _ => "other"
                    };
            }
            """,
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        1
                            => "one",

                        2
                            => // two
                                "two",

                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchExpressionArmSyntax),
            typeof(SwitchExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_multiline_result_moves_only_its_start_below_trailing_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        ↓1 => @"first
              exact second line"↑,

                        _ => "other"
                    };
            }
            """,
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        1 =>
                            @"first
              exact second line",

                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchExpressionArmSyntax),
            typeof(SwitchExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_predicted_multiline_result_moves_below_trailing_arrow_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static string Run(System.Func<string> f) => f();

                string M(int x) =>
                    x switch
                    {
                        1 => "one",

                        ↓_ => Run(() => { return "other"; })↑
                    };
            }
            """,
            """
            class C
            {
                static string Run(System.Func<string> f) => f();

                string M(int x) =>
                    x switch
                    {
                        1 => "one",

                        _ =>
                            Run(
                                () =>
                                {
                                    return "other";
                                }
                            )
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchExpressionArmSyntax),
            typeof(SwitchExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            ExplicitUniqueAttribute = "Multiline pattern"
        )
    ]
    public Task Fix_multiline_pattern_moves_following_when_clause_or_arrow_to_arm_level_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        ↓> 0
                        and < 99 when x > 50 => "upper"↑,

                        ↓< 0
                        or > 999 => "outside"↑,

                        ↓> 100
                        and < 200 =>
                            "middle"↑,

                        _ => "other"
                    };
            }
            """,
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        > 0
                        and < 99
                            when x > 50
                            => "upper",

                        < 0
                        or > 999
                            => "outside",

                        > 100
                        and < 200
                            => "middle",

                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchExpressionArmSyntax),
            typeof(SwitchExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            ExplicitUniqueAttribute = "Multiline when clause"
        )
    ]
    public Task Fix_multiline_when_clause_starts_at_arm_level_plus_one_and_puts_arrow_on_own_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        ↓int n when
                                n < 0
                                || n > 999 => "outside"↑,

                        _ => "other"
                    };
            }
            """,
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        int n
                            when
                                n < 0
                                || n > 999
                            => "outside",

                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchExpressionArmSyntax),
            typeof(SwitchExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_separated_when_clause_uses_arm_level_plus_one_removing_gaps_and_moving_arrow_to_own_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        ↓int n

                    when n > 99 => "big"↑,

                        _ => "other"
                    };
            }
            """,
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        int n
                            when n > 99
                            => "big",

                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchExpressionArmSyntax),
            typeof(SwitchExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_around_when_clause_and_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(int x) =>
                    x switch
                    {
                        ↓(0) 	when x > -1  =>  1↑,
                        _ => 2
                    };
            }
            """,
            """
            class C
            {
                int M(int x) =>
                    x switch
                    {
                        (0) when x > -1 => 1,
                        _ => 2
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchExpressionArmSyntax),
            typeof(SwitchExpressionSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_around_when_clause_and_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        ↓(0)when (x > -1)=>"zero"↑,

                        ↓1
                            =>"one"↑,

                        _ => "other"
                    };
            }
            """,
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        (0) when (x > -1) => "zero",

                        1
                            => "one",

                        _ => "other"
                    };
            }
            """
        );
}

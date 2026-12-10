using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BinaryPattern;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(BinaryPatternSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_inline_units_parenthesized_operands_and_canonical_chopped_unit() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        >= 0 and < 10 => "and",
                        < -100 or > 1000 => "or",
                        (> 10 and < 20) or (> 30 and < 40) => "parenthesized operands",

                        > 200
                        and < 300
                        and not 250
                        and not 260
                            => "chopped",

                        not 50 and not 60 and not 70 => "three operands",
                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryPatternSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.Fix,
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_more_than_three_operands_chops_whole_unit_of_mixed_and_or() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        ↓> 0 and < 10 or > 100 and < 200↑
                            => "a",

                        _ => "b"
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
                        and < 10
                        or > 100
                        and < 200
                            => "a",

                        _ => "b"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryPatternSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_text_over_fifty_characters_chops_whole_unit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(long x) =>
                    x switch
                    {
                        > 1000000000 and < 20000000000 and not 15000000000 => "fifty",

                        ↓> -2000000000 and < -1000000000 and not -1500000000↑
                            => "fifty one",

                        _ => "other"
                    };
            }
            """,
            """
            class C
            {
                string M(long x) =>
                    x switch
                    {
                        > 1000000000 and < 20000000000 and not 15000000000 => "fifty",

                        > -2000000000
                        and < -1000000000
                        and not -1500000000
                            => "fifty one",

                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryPatternSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant
    )]
    public Task Fix_multiline_operand_chops_whole_unit_leaving_operand_interior_unchanged() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(string s) =>
                    s switch
                    {
                        ↓not null and {
                            Length: > 0
                        }↑
                            => "a",

                        _ => "b"
                    };
            }
            """,
            """
            class C
            {
                string M(string s) =>
                    s switch
                    {
                        not null
                        and
                        {
                            Length: > 0
                        }
                            => "a",

                        _ => "b"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryPatternSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        DotnetFormatCompatibility = false
    )]
    public Task Fix_multiline_property_operand_stays_on_operator_line_when_dotnet_format_compatibility_is_disabled() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithDotnetFormatCompatibility(false)
            .VerifyAsync(
                """
                class C
                {
                    string M(string s) =>
                        s switch
                        {
                            ↓not null and {
                                Length: > 0
                            }↑
                                => "a",

                            _ => "b"
                        };
                }
                """,
                """
                class C
                {
                    string M(string s) =>
                        s switch
                        {
                            not null
                            and {
                                Length: > 0
                            }
                                => "a",

                            _ => "b"
                        };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BinaryPatternSyntax),
        typeof(IsPatternExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_bare_multiline_property_operands_aligned_to_enclosing_member_in_compat_mode() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class Target
            {
                public int A;
                public int B;
            }

            class C
            {
                bool M(Target t) =>
                    t
                        is
                {
                    A: 1,
                    B: 2
                }
                        or
                {
                    A: 3,
                    B: 4
                };

                bool Mixed(Target c) =>
                    c
                        is Target
                        {
                            A: 1,
                            B: 2
                        }
                        or
                        {
                            A: 3,
                            B: 4
                        };

                bool InList(Target[] items) =>
                    items is [
                        {
                            A: 1,
                            B: 2
                        }
                        or
                        {
                            A: 3,
                            B: 4
                        }
                    ];
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryPatternSyntax),
        typeof(IsPatternExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_bare_multiline_property_operands_align_to_enclosing_member_in_compat_mode() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class Target
            {
                public int A;
                public int B;
            }

            class C
            {
                bool M(Target t) =>
                    ↓t is {
                        A: 1,
                        B: 2
                    } or {
                        A: 3,
                        B: 4
                    }↑;
            }
            """,
            """
            class Target
            {
                public int A;
                public int B;
            }

            class C
            {
                bool M(Target t) =>
                    t
                        is
                {
                    A: 1,
                    B: 2
                }
                        or
                {
                    A: 3,
                    B: 4
                };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryPatternSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_authored_break_inside_short_unit_chops_whole_unit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        ↓> 0 and
                        < 10↑
                            => "a",

                        ↓< -100 or > 100↑
                        or 50
                            => "b",

                        _ => "c"
                    };
            }
            """,
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        > 0 and < 10
                            => "a",

                        < -100
                        or > 100
                        or 50
                            => "b",

                        _ => "c"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryPatternSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_lone_operator_joins_right_operand() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        ↓> 0
                        and
                        < 10↑
                            => "a",

                        _ => "b"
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
                        and < 10
                            => "a",

                        _ => "b"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryPatternSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_misaligned_operators_align_with_first_operand_and_gaps_are_removed() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        ↓> 0
                      and < 100

                                and not 50
                    or 1000↑
                            => "a",

                        _ => "b"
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
                        and < 100
                        and not 50
                        or 1000
                            => "a",

                        _ => "b"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryPatternSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_unprotected_trailing_operator_moves_while_commented_one_stays() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        ↓> 0 and // first
                        < 100 and
                        not 50↑
                            => "a",

                        _ => "b"
                    };
            }
            """,
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        > 0 and // first
                        < 100
                        and not 50
                            => "a",

                        _ => "b"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryPatternSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.Fix,
        Trigger.MissingWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_missing_whitespace_around_pattern_keywords() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(int x) =>
                    x switch
                    {
                        ↓(0)and(< 1)↑ => 1,
                        ↓(2)or(3)↑ => 2,
                        _ => 0
                    };
            }
            """,
            """
            class C
            {
                int M(int x) =>
                    x switch
                    {
                        (0) and (< 1) => 1,
                        (2) or (3) => 2,
                        _ => 0
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryPatternSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_excess_whitespace_around_pattern_keywords() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(int x) =>
                    x switch
                    {
                        ↓0	 and  < 1↑ => 1,
                        ↓2  or  3↑ => 2,
                        _ => 0
                    };
            }
            """,
            """
            class C
            {
                int M(int x) =>
                    x switch
                    {
                        0 and < 1 => 1,
                        2 or 3 => 2,
                        _ => 0
                    };
            }
            """
        );
}

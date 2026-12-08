using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SwitchExpressionArm;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(SwitchExpressionArmSyntax),
        typeof(SwitchExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        Items = ItemCount.Single,
        MaxLineLength = 44
    )]
    public Task No_diagnostic_for_arm_with_when_clause_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                class C
                {
                    static string Describe(int n) => "";

                    string M(int x) =>
                        x switch
                        {
                            int n when n > 9 => Describe(n),

                            _ => "other"
                        };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(SwitchExpressionArmSyntax),
        typeof(SwitchExpressionSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Single,
        MaxLineLength = 43
    )]
    public Task Fix_arm_one_above_limit_moves_arrow_and_result_intact_to_arm_level_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(43)
            .VerifyAsync(
                """
                class C
                {
                    static string Describe(int n) => "";

                    string M(int x) =>
                        x switch
                        {
                            ↓int n when n > 9 => Describe(n)↑,

                            _ => "other"
                        };
                }
                """,
                """
                class C
                {
                    static string Describe(int n) => "";

                    string M(int x) =>
                        x switch
                        {
                            int n when n > 9
                                => Describe(n),

                            _ => "other"
                        };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(SwitchExpressionArmSyntax),
        typeof(SwitchExpressionSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Single,
        MaxLineLength = 37
    )]
    public Task Fix_arm_still_overlong_after_arrow_moves_when_clause_to_arm_level_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(37)
            .VerifyAsync(
                """
                class C
                {
                    string M(int x) =>
                        x switch
                        {
                            ↓int n when n > 9 && n < 99 => "a"↑,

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
                                when n > 9 && n < 99
                                => "a",

                            _ => "other"
                        };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(SwitchExpressionArmSyntax),
        typeof(SwitchExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        Items = ItemCount.Multiple,
        MaxLineLength = 30
    )]
    public Task No_diagnostic_for_unavoidable_width_after_when_clause_and_arrow_are_separated() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    string M(int x, bool b) =>
                        x switch
                        {
                            int n
                                when !!!!!!!!!!!!!!b
                                => "n",

                            > 1000000000
                                => "big",

                            _ => "c"
                        };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(SwitchExpressionArmSyntax),
        typeof(SwitchExpressionSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 80
    )]
    public Task Fix_overwidth_when_condition_places_operands_past_when_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(80)
            .VerifyAsync(
                """
                class C
                {
                    static int M(string left, string right) =>
                        ↓(left, right) switch
                        {
                            _ when left.Contains(right.Trim()) && right.Contains(left.Trim()) => 1,
                            _ => 0
                        }↑;
                }
                """,
                """
                class C
                {
                    static int M(string left, string right) =>
                        (left, right) switch
                        {
                            _
                                when
                                    left.Contains(right.Trim())
                                    && right.Contains(left.Trim())
                                => 1,

                            _ => 0
                        };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(SwitchExpressionArmSyntax),
        typeof(SwitchExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_for_when_arm_at_seventy_characters() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                static string DescribeVeryLongValueName(int n, string s) => "";

                string M(int x) =>
                    x switch
                    {
                        int value when value > 9 => DescribeVeryLongValueName(value, "123456"),
                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(SwitchExpressionArmSyntax),
        typeof(SwitchExpressionSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public Task Fix_when_arm_at_seventy_one_characters_moves_arrow_and_keeps_short_when_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static string DescribeVeryLongValueName(int n, string s) => "";

                string M(int x) =>
                    ↓x switch
                    {
                        int value when value > 9 => DescribeVeryLongValueName(value, "1234567"),
                        _ => "other"
                    }↑;
            }
            """,
            """
            class C
            {
                static string DescribeVeryLongValueName(int n, string s) => "";

                string M(int x) =>
                    x switch
                    {
                        int value when value > 9
                            => DescribeVeryLongValueName(value, "1234567"),

                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(SwitchExpressionArmSyntax),
        typeof(SwitchExpressionSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Below,
        Items = ItemCount.Multiple
    )]
    public Task Fix_when_arm_over_seventy_with_header_over_fifty_moves_when_and_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static string Describe(string s) => s;

                string M(object x) =>
                    ↓x switch
                    {
                        string longTextValue when longTextValue.Length > 10 => Describe(longTextValue),
                        _ => "other"
                    }↑;
            }
            """,
            """
            class C
            {
                static string Describe(string s) => s;

                string M(object x) =>
                    x switch
                    {
                        string longTextValue
                            when longTextValue.Length > 10
                            => Describe(longTextValue),

                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(SwitchExpressionArmSyntax),
        typeof(SwitchExpressionSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public Task Fix_discard_when_arm_over_seventy_with_header_over_fifty_keeps_when_with_discard() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(string longTextValue) =>
                    ↓longTextValue switch
                    {
                        _ when longTextValue.StartsWith("prefix", System.StringComparison.Ordinal) => 1,
                        _ => 0
                    }↑;
            }
            """,
            """
            class C
            {
                int M(string longTextValue) =>
                    longTextValue switch
                    {
                        _ when longTextValue.StartsWith("prefix", System.StringComparison.Ordinal)
                            => 1,

                        _ => 0
                    };
            }
            """
        );
}

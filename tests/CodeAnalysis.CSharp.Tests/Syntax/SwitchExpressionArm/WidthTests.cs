using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SwitchExpressionArm;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(SwitchExpressionArmSyntax),
            typeof(SwitchExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            Items = ItemCount.Single,
            MaxLineLength = 44
        )
    ]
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
    [
        TestArea(
            typeof(SwitchExpressionArmSyntax),
            typeof(SwitchExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 43
        )
    ]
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
    [
        TestArea(
            typeof(SwitchExpressionArmSyntax),
            typeof(SwitchExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 37
        )
    ]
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
    [
        TestArea(
            typeof(SwitchExpressionArmSyntax),
            typeof(SwitchExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 30
        )
    ]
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
    [
        TestArea(
            typeof(SwitchExpressionArmSyntax),
            typeof(SwitchExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 80
        )
    ]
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
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AssignmentExpression;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(AssignmentExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 28
        )
    ]
    public Task No_diagnostic_for_full_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                class C
                {
                    void M(int total)
                    {
                        total += 1234567890;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AssignmentExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 27
        )
    ]
    public Task Fix_splits_after_trailing_operator_when_line_exceeds_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                class C
                {
                    void M(int total)
                    {
                        ↓total += 1234567890↑;
                    }
                }
                """,
                """
                class C
                {
                    void M(int total)
                    {
                        total +=
                            1234567890;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AssignmentExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 30,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_for_unavoidable_width_after_leading_operator_or_separated_right() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    void M(string text)
                    {
                        text
                            = "A string longer than the configured limit";

                        text ??=
                            "A string longer than the configured limit";
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AssignmentExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 30,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_for_overwidth_right_after_narrow_left_target() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    void M(string ab)
                    {
                        ab = "A string longer than the configured limit";
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AssignmentExpressionSyntax),
            typeof(AssignmentExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 20
        )
    ]
    public Task Fix_chained_assignment_splits_outer_first_and_aligns_targets() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    int first;
                    int second;
                    int third;

                    void M()
                    {
                        ↓first = second = third = 1234567890↑;
                    }
                }
                """,
                """
                class C
                {
                    int first;
                    int second;
                    int third;

                    void M()
                    {
                        first =
                            second =
                            third =
                                1234567890;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AssignmentExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 20
        )
    ]
    public Task Fix_excess_whitespace_in_chained_assignment_places_inner_assignment_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    void M(
                        int a,
                        int b,
                        int c
                    )
                    {
                        a =
                            ↓b  = c = 1↑;
                    }
                }
                """,
                """
                class C
                {
                    void M(
                        int a,
                        int b,
                        int c
                    )
                    {
                        a =
                            b =
                            c = 1;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AssignmentExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 20
        )
    ]
    public Task Fix_overwidth_chained_assignment_places_inner_targets_at_one_level_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    int a;
                    int b;
                    int c;

                    void M()
                    {
                        ↓a = b = c = 1↑;
                    }
                }
                """,
                """
                class C
                {
                    int a;
                    int b;
                    int c;

                    void M()
                    {
                        a =
                            b =
                            c = 1;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AssignmentExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30
        )
    ]
    public Task Fix_excess_spacing_keeps_left_part_width_for_value_split_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    string M(string a)
                    {
                        return ↓a  = "very long string"↑;
                    }
                }
                """,
                """
                class C
                {
                    string M(string a)
                    {
                        return a =
                            "very long string";
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AssignmentExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 24
        )
    ]
    public Task Fix_overwidth_binary_value_keeps_operator_after_element_access_target() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C
                {
                    int[] a = [];

                    int F(
                        int row,
                        int column
                    )
                        => row;

                    void M(int row)
                    {
                        ↓a[row] += F(row, row) + F(row, row)↑;
                    }
                }
                """,
                """
                class C
                {
                    int[] a = [];

                    int F(
                        int row,
                        int column
                    )
                        => row;

                    void M(int row)
                    {
                        a[row] +=
                            F(row, row)
                            + F(
                                row,
                                row
                            );
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AssignmentExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 27
        )
    ]
    public Task Fix_operator_moves_below_target_that_would_chop_only_for_it_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                class C
                {
                    void M↓(bool[] flags, int i)↑
                    {
                        ↓flags[i + 1000000] =
                            i + 1 < flags.Length↑;
                    }
                }
                """,
                """
                class C
                {
                    void M(
                        bool[] flags,
                        int i
                    )
                    {
                        flags[i + 1000000]
                            = i + 1
                                < flags.Length;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AssignmentExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 21
        )
    ]
    public Task Fix_joinable_value_break_splits_after_operator_when_the_joined_value_fits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(21)
            .VerifyAsync(
                """
                class C
                {
                    void M(int x)
                    {
                        int longName;
                        ↓longName = -
                            x + 1↑;
                    }
                }
                """,
                """
                class C
                {
                    void M(int x)
                    {
                        int longName;

                        longName =
                            -x + 1;
                    }
                }
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AssignmentExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(AssignmentExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment
        )
    ]
    public Task No_diagnostic_for_inline_and_authored_operator_placements() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(ref int a, ref int r)
                {
                    a = 1;
                    a +=/* value */  1;
                    r = ref a;

                    a -=
                        1;

                    a
                        *= 1;

                    a // target
                        /= // operator
                            1;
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
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_for_multiline_right_below_trailing_or_beside_leading_operator() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(string text)
                {
                    text =
                        @"first
            exact second line";

                    text
                        += @"first
            exact second line";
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
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_multiline_target_moves_operator_below_at_target_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int a, int b, int[,] grid, (int, int, int) values)
                {
                    ↓(
                        a,
                        b
                    ) = (b, a)↑;

                    ↓grid[
                        a,
                        b
                    ] += 1↑;

                    ↓var (firstValue,
                        secondValue, thirdValue) =
                        values↑;
                }
            }
            """,
            """
            class C
            {
                void M(int a, int b, int[,] grid, (int, int, int) values)
                {
                    (
                        a,
                        b
                    )
                        = (b, a);

                    grid[
                        a,
                        b
                    ]
                        += 1;

                    var (
                        firstValue,
                        secondValue,
                        thirdValue
                    )
                        = values;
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
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_removes_right_gaps_after_trailing_operator_in_every_kind() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int a, object o)
                {
                    ↓a =


              1↑;

                    ↓a +=
            1↑;

                    ↓a -=

                            1↑;

                    ↓a *=
            1↑;

                    ↓a /=
            1↑;

                    ↓a %=
            1↑;

                    ↓a &=
            1↑;

                    ↓a ^=
            1↑;

                    ↓a |=
            1↑;

                    ↓a <<=
            1↑;

                    ↓a >>=
            1↑;

                    ↓a >>>=
            1↑;

                    ↓o ??=
            o↑;
                }
            }
            """,
            """
            class C
            {
                void M(int a, object o)
                {
                    a =
                        1;

                    a +=
                        1;

                    a -=
                        1;

                    a *=
                        1;

                    a /=
                        1;

                    a %=
                        1;

                    a &=
                        1;

                    a ^=
                        1;

                    a |=
                        1;

                    a <<=
                        1;

                    a >>=
                        1;

                    a >>>=
                        1;

                    o ??=
                        o;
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
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.NoBlankLines
        )
    ]
    public Task Fix_misaligned_leading_operator_uses_continuation_in_every_kind() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int a, object o)
                {
                    ↓a
            = 1↑;

                    ↓a
              += 1↑;

                    ↓a
                    -= 1↑;

                    ↓a
                            *= 1↑;

                    ↓a
                  /= 1↑;

                    ↓a
            %= 1↑;

                    ↓a
              &= 1↑;

                    ↓a
                    ^= 1↑;

                    ↓a
                            |= 1↑;

                    ↓a
                  <<= 1↑;

                    ↓a
            >>= 1↑;

                    ↓a
              >>>= 1↑;

                    ↓o
                    ??= o↑;
                }
            }
            """,
            """
            class C
            {
                void M(int a, object o)
                {
                    a
                        = 1;

                    a
                        += 1;

                    a
                        -= 1;

                    a
                        *= 1;

                    a
                        /= 1;

                    a
                        %= 1;

                    a
                        &= 1;

                    a
                        ^= 1;

                    a
                        |= 1;

                    a
                        <<= 1;

                    a
                        >>= 1;

                    a
                        >>>= 1;

                    o
                        ??= o;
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
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_trailing_operator_moves_multiline_right_below_without_shifting_its_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(string text)
                {
                    ↓text += @"first
            exact second line"↑;
                }
            }
            """,
            """
            class C
            {
                void M(string text)
                {
                    text +=
                        @"first
            exact second line";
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
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_lone_operator_joins_target_or_after_protected_target_joins_right() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int a)
                {
                    ↓a

                        -=


                  1↑;

                    ↓a // keep
                        -=

                  1↑;
                }
            }
            """,
            """
            class C
            {
                void M(int a)
                {
                    a -=
                        1;

                    a // keep
                        -= 1;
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
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_separated_operator_removes_target_gap_without_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int a)
                {
                    ↓a

              = 1↑;
                }
            }
            """,
            """
            class C
            {
                void M(int a)
                {
                    a
                        = 1;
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
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_trailing_comment_stays_after_operator_and_right_is_reindented() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int a)
                {
                    ↓a |= // reason
            1↑;
                }
            }
            """,
            """
            class C
            {
                void M(int a)
                {
                    a |= // reason
                        1;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AssignmentExpressionSyntax),
            typeof(AssignmentExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_chained_targets_sharing_one_continuation_level() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int first, int second, int third)
                {
                    first =
                        second =
                        third =
                            1;

                    first
                        = second
                        = third = 1;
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
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_chained_assignment_staircase_aligns_targets() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int first, int second, int third)
                {
                    first =
                        ↓second =
                            third = 1↑;
                }
            }
            """,
            """
            class C
            {
                void M(int first, int second, int third)
                {
                    first =
                        second =
                        third = 1;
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
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_around_assignment_operators() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(ref int a, ref int r, string s)
                {
                    ↓a=1↑;
                    ↓r=ref a↑;
                    ↓a+=1↑;
                    ↓a-=1↑;
                    ↓a*=1↑;
                    ↓a/=1↑;
                    ↓a%=1↑;
                    ↓a&=1↑;
                    ↓a^=1↑;
                    ↓a|=1↑;
                    ↓a<<=1↑;
                    ↓a>>=1↑;
                    ↓s??="x"↑;
                    ↓a>>>=1↑;
                }
            }
            """,
            """
            class C
            {
                void M(ref int a, ref int r, string s)
                {
                    a = 1;
                    r = ref a;
                    a += 1;
                    a -= 1;
                    a *= 1;
                    a /= 1;
                    a %= 1;
                    a &= 1;
                    a ^= 1;
                    a |= 1;
                    a <<= 1;
                    a >>= 1;
                    s ??= "x";
                    a >>>= 1;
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
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_around_assignment_operators() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(ref int a, ref int r, string s)
                {
                    ↓a	 =  1↑;
                    ↓r	 =  ref a↑;
                    ↓a	 +=  1↑;
                    ↓a	 -=  1↑;
                    ↓a	 *=  1↑;
                    ↓a	 /=  1↑;
                    ↓a	 %=  1↑;
                    ↓a	 &=  1↑;
                    ↓a	 ^=  1↑;
                    ↓a	 |=  1↑;
                    ↓a	 <<=  1↑;
                    ↓a	 >>=  1↑;
                    ↓s	 ??=  "x"↑;
                    ↓a	 >>>=  1↑;
                }
            }
            """,
            """
            class C
            {
                void M(ref int a, ref int r, string s)
                {
                    a = 1;
                    r = ref a;
                    a += 1;
                    a -= 1;
                    a *= 1;
                    a /= 1;
                    a %= 1;
                    a &= 1;
                    a ^= 1;
                    a |= 1;
                    a <<= 1;
                    a >>= 1;
                    s ??= "x";
                    a >>>= 1;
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
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            ExplicitUniqueAttribute = "Comment after the trailing operator"
        )
    ]
    public Task Fix_guarded_trailing_operator_after_multiline_target_moves_below_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int a, int b)
                {
                    ↓(
                        a,
                        b
                    ) = // c
                        (b, a)↑;
                }
            }
            """,
            """
            class C
            {
                void M(int a, int b)
                {
                    (
                        a,
                        b
                    )
                        = // c
                            (b, a);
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
            MaxLineLength = 50,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_value_below_guarded_leading_operator_places_arguments_at_value_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    void M(int a)
                    {
                        a // keep
                            = // keep
                                Call↓(1000000000, 2000000000, 3000000000, 4000000000)↑;
                    }

                    int Call(long a, long b, long c, long d) => 0;
                }
                """,
                """
                class C
                {
                    void M(int a)
                    {
                        a // keep
                            = // keep
                                Call(
                                    1000000000,
                                    2000000000,
                                    3000000000,
                                    4000000000
                                );
                    }

                    int Call(long a, long b, long c, long d) => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AssignmentExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_inline_switch_after_leading_operator_places_braces_at_the_operator_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M(int x)
                    {
                        int y;

                        y
                            = ↓x switch { 1 => 2, _ => 3 }↑;
                    }
                }
                """,
                """
                class C
                {
                    void M(int x)
                    {
                        int y;

                        y
                            = x switch
                            {
                                1 => 2,
                                _ => 3
                            };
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
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_leading_discard_assignment_with_inline_or_separated_multiline_value() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                static int Call(int a, int b) => a + b;

                void M()
                {
                    _ = Call(
                        1,
                        2
                    );

                    _ =
                        Call(
                            1,
                            2
                        );
                }
            }
            """
        );
}

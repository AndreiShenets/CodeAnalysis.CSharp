using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConditionalExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ConditionalExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_inline_conditional_without_nested_conditional_branch() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                static int Pick(int value) => value;

                void M(bool isA, bool isB, ref int first, ref int second)
                {
                    var plain = isA ? 1 : 2;
                    var inArgument = isA ? Pick(isB ? 1 : 2) : 3;
                    ref int chosen = ref isA ? ref first : ref second;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_chopped_conditionals_with_nested_conditionals_in_staircase() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC)
                {
                    var single =
                        isA
                            ? 1
                            : 2;

                    var whenFalse =
                        isA
                            ? 1
                            : isB
                                ? 2
                                : 0;

                    var whenTrue =
                        isA
                            ? isB
                                ? 1
                                : 2
                            : 3;

                    var both =
                        isA
                            ? isB
                                ? 1
                                : 2
                            : isC
                                ? 3
                                : 4;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment
    )]
    public Task No_diagnostic_when_comments_protect_trailing_or_lone_operators() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(bool isA)
                {
                    var trailing =
                        isA ? // when true
                            1 : // when false
                            2;

                    var lone =
                        isA // condition
                            ? // when true
                            1
                            : 2;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_nested_conditional_branch_chops_every_conditional_in_staircase() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC)
                {
                    var whenFalse =
                        ↓isA ? 1 : isB ? 2 : 0↑;

                    var whenTrue =
                        ↓isA ? isB ? 1 : 2 : 3↑;

                    var both =
                        ↓isA ? isB ? 1 : 2 : isC ? 3 : 4↑;

                    var parenthesized =
                        ↓isA ? 1 : (isB ? 2 : 0)↑;
                }
            }
            """,
            """
            class C
            {
                void M(bool isA, bool isB, bool isC)
                {
                    var whenFalse =
                        isA
                            ? 1
                            : isB
                                ? 2
                                : 0;

                    var whenTrue =
                        isA
                            ? isB
                                ? 1
                                : 2
                            : 3;

                    var both =
                        isA
                            ? isB
                                ? 1
                                : 2
                            : isC
                                ? 3
                                : 4;

                    var parenthesized =
                        isA
                            ? 1
                            : (
                                isB
                                    ? 2
                                    : 0
                            );
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_authored_break_at_any_operator_boundary_chops_whole_conditional() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA)
                {
                    var beforeQuestion =
                        ↓isA
                            ? 1 : 2↑;

                    var beforeColon =
                        ↓isA ? 1
                            : 2↑;
                }
            }
            """,
            """
            class C
            {
                void M(bool isA)
                {
                    var beforeQuestion =
                        isA
                            ? 1
                            : 2;

                    var beforeColon =
                        isA
                            ? 1
                            : 2;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.Literal,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_multiline_condition_or_branch_chops_leaving_its_interior_unchanged() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB)
                {
                    var condition =
                        ↓isA
                        && isB ? 1 : 2↑;

                    var whenTrue =
                        ↓isA ? @"first
            second" : ""↑;

                    var whenFalse =
                        ↓isA ? "" : @"first
            second"↑;
                }
            }
            """,
            """
            class C
            {
                void M(bool isA, bool isB)
                {
                    var condition =
                        isA
                        && isB
                            ? 1
                            : 2;

                    var whenTrue =
                        isA
                            ? @"first
            second"
                            : "";

                    var whenFalse =
                        isA
                            ? ""
                            : @"first
            second";
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_trailing_operators_join_and_lone_operators_lead_with_their_branches() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA)
                {
                    var trailing =
                        ↓isA ?
                            1 :
                            2↑;

                    var lone =
                        ↓isA
                            ?
                            1
                            :
                            2↑;
                }
            }
            """,
            """
            class C
            {
                void M(bool isA)
                {
                    var trailing =
                        isA ? 1 : 2;

                    var lone =
                        isA
                            ? 1
                            : 2;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_misaligned_operators_use_condition_line_baseline_plus_one_in_staircase() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB)
                {
                    var misaligned =
                        ↓isA
                        ? 1
                                    : isB
                          ? 2
                        : 0↑;
                }
            }
            """,
            """
            class C
            {
                void M(bool isA, bool isB)
                {
                    var misaligned =
                        isA
                            ? 1
                            : isB
                                ? 2
                                : 0;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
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
                void M(bool isA)
                {
                    var value =
                        ↓isA ? // when true
                            1 :
                            2↑;
                }
            }
            """,
            """
            class C
            {
                void M(bool isA)
                {
                    var value =
                        isA ? // when true
                            1
                            : 2;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_blank_lines_at_operator_boundaries_are_removed() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA)
                {
                    var value =
                        ↓isA

                            ? 1


                            : 2↑;
                }
            }
            """,
            """
            class C
            {
                void M(bool isA)
                {
                    var value =
                        isA
                            ? 1
                            : 2;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.MissingWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_missing_whitespace_at_question_and_colon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool b)
                {
                    var x = ↓b?1:2↑;
                }
            }
            """,
            """
            class C
            {
                void M(bool b)
                {
                    var x = b ? 1 : 2;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_excess_whitespace_at_question_and_colon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool b)
                {
                    var x = ↓b 	?  1  :  2↑;
                }
            }
            """,
            """
            class C
            {
                void M(bool b)
                {
                    var x = b ? 1 : 2;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalExpressionSyntax),
        typeof(BinaryExpressionSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_branches_with_multiline_leftmost_binary_operand_move_below_question_and_colon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(bool cond, bool a, bool b, bool c, bool d, bool e, bool f)
                {
                    return ↓cond
                        ? (
                            a
                            && b
                        )
                            || c
                        : (
                            d
                            && e
                        )
                            || f↑;
                }
            }
            """,
            """
            class C
            {
                bool M(bool cond, bool a, bool b, bool c, bool d, bool e, bool f)
                {
                    return cond
                        ?
                            (
                                a
                                && b
                            )
                            || c
                        :
                            (
                                d
                                && e
                            )
                            || f;
                }
            }
            """
        );
}

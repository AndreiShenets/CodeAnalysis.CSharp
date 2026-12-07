using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParenthesizedExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ParenthesizedExpressionSyntax),
            typeof(BinaryExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_parentheses_and_canonical_multiline_parentheses() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                bool M(bool isA, bool isB, bool isC, bool isD, bool isE)
                {
                    var spaced = (isA || isB);
                    var nested = ((isA));

                    var unit =
                        (isA || isB)
                        && isC
                        && isD
                        && isE;

                    var authored =
                        (
                            isA || isB
                        );

                    return (
                        isA
                        || isB
                        || isC
                        || isD
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParenthesizedExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_multiline_content_starts_after_open_paren_and_close_paren_uses_parentheses_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(bool isA, bool isB, bool isC, bool isD)
                {
                    return ↓(isA
                        || isB
                        || isC
                        || isD)↑;
                }
            }
            """,
            """
            class C
            {
                bool M(bool isA, bool isB, bool isC, bool isD)
                {
                    return (
                        isA
                        || isB
                        || isC
                        || isD
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParenthesizedExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_content_predicted_multiline_expands_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(bool isA, bool isB, bool isC, bool isD)
                {
                    return ↓(isA || isB || isC || isD)↑;
                }
            }
            """,
            """
            class C
            {
                bool M(bool isA, bool isB, bool isC, bool isD)
                {
                    return (
                        isA
                        || isB
                        || isC
                        || isD
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParenthesizedExpressionSyntax),
            typeof(ParenthesizedExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_nested_parentheses_predicted_multiline_expand_each_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(bool isA, bool isB, bool isC, bool isD)
                {
                    return ↓((isA || isB || isC || isD))↑;
                }
            }
            """,
            """
            class C
            {
                bool M(bool isA, bool isB, bool isC, bool isD)
                {
                    return (
                        (
                            isA
                            || isB
                            || isC
                            || isD
                        )
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParenthesizedExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_authored_break_at_either_boundary_takes_canonical_shape_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(bool isA, bool isB)
                {
                    var first =
                        ↓(

                                isA || isB)↑;

                    var second =
                        ↓(isA || isB

                                )↑;

                    return first && second;
                }
            }
            """,
            """
            class C
            {
                bool M(bool isA, bool isB)
                {
                    var first =
                        (
                            isA || isB
                        );

                    var second =
                        (
                            isA || isB
                        );

                    return first && second;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParenthesizedExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_trailing_open_paren_comment_stays_and_standalone_close_paren_comment_uses_content_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(bool isA, bool isB)
                {
                    var value =
                        ↓( // why
                        isA || isB
                    // end
                            )↑;

                    return value;
                }
            }
            """,
            """
            class C
            {
                bool M(bool isA, bool isB)
                {
                    var value =
                        ( // why
                            isA || isB
                            // end
                        );

                    return value;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParenthesizedExpressionSyntax),
            typeof(ArrowExpressionClauseSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_inside_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(int x) => ↓( x	)↑;
            }
            """,
            """
            class C
            {
                int M(int x) => (x);
            }
            """
        );
}

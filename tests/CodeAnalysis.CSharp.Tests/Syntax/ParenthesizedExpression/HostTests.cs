using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParenthesizedExpression;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ParenthesizedExpressionSyntax),
            typeof(BinaryExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_predicted_multiline_first_operand_after_return_chops_unit_and_closes_at_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(bool isA, bool isB, bool isC, bool isD, bool isE)
                {
                    return ↓(isA || isB || isC || isD) && isE↑;
                }
            }
            """,
            """
            class C
            {
                bool M(bool isA, bool isB, bool isC, bool isD, bool isE)
                {
                    return (
                        isA
                        || isB
                        || isC
                        || isD
                    )
                        && isE;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParenthesizedExpressionSyntax),
            typeof(BinaryExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_right_operand_after_leading_operator_uses_operator_level_as_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD, bool isE)
                {
                    var ok =
                        isE
                        && ↓(isA || isB || isC || isD)↑;
                }
            }
            """,
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD, bool isE)
                {
                    var ok =
                        isE
                        && (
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
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_equals_value_moves_predicted_multiline_parentheses_below_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    var ok ↓= (isA || isB || isC || isD)↑;
                }
            }
            """,
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    var ok =
                        (
                            isA
                            || isB
                            || isC
                            || isD
                        );
                }
            }
            """
        );
}

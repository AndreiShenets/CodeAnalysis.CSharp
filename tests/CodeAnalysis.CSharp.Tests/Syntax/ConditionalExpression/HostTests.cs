using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConditionalExpression;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ConditionalExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_equals_value_moves_chopped_conditional_below_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB)
                {
                    var value ↓= isA ? 1 : isB ? 2 : 0↑;
                }
            }
            """,
            """
            class C
            {
                void M(bool isA, bool isB)
                {
                    var value =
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
    [
        TestArea(
            typeof(ConditionalExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_return_keeps_condition_inline_and_operators_use_statement_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(bool isA, bool isB)
                {
                    return ↓isA ? 1 : isB ? 2 : 0↑;
                }
            }
            """,
            """
            class C
            {
                int M(bool isA, bool isB)
                {
                    return isA
                        ? 1
                        : isB
                            ? 2
                            : 0;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ConditionalExpressionSyntax),
            typeof(ArgumentSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_argument_chopped_conditional_chops_argument_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static void Use(int value) { }

                void M(bool isA, bool isB)
                {
                    Use↓(isA ? 1 : isB ? 2 : 0)↑;
                }
            }
            """,
            """
            class C
            {
                static void Use(int value) { }

                void M(bool isA, bool isB)
                {
                    Use(
                        isA
                            ? 1
                            : isB
                                ? 2
                                : 0
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ConditionalExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            ExplicitUniqueAttribute = "Joinable break inside a branch argument"
        )
    ]
    public Task Fix_joinable_argument_break_keeps_conditional_host_single_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int F(int value) => value;

                void M(bool b)
                {
                    int v = b ? F(↓value
                        :↑ 1) : 0;
                }
            }
            """,
            """
            class C
            {
                int F(int value) => value;

                void M(bool b)
                {
                    int v = b ? F(value: 1) : 0;
                }
            }
            """
        );
}

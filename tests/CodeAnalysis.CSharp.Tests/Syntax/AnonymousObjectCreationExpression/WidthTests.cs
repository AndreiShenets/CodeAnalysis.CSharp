using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AnonymousObjectCreationExpression;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(AnonymousObjectCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_three_members_at_fifty_characters() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                object exactlyFifty =
                    new { Alpha = 1, Bravo = 2, CharlieDelta = 30000 };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AnonymousObjectCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_four_members_or_fifty_one_characters_expand_in_place_or_below_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object fourShort =
                    ↓new { A = 1, B = 2, C = 3, D = 4 }↑;

                object fiftyOne =
                    ↓new { Alpha = 1, Bravo = 2, CharlieDelta = 300000 }↑;

                object inline ↓= new { First = 1, Second = 2, Third = 3, Fourth = 4 }↑;
            }
            """,
            """
            class C
            {
                object fourShort =
                    new
                    {
                        A = 1,
                        B = 2,
                        C = 3,
                        D = 4
                    };

                object fiftyOne =
                    new
                    {
                        Alpha = 1,
                        Bravo = 2,
                        CharlieDelta = 300000
                    };

                object inline =
                    new
                    {
                        First = 1,
                        Second = 2,
                        Third = 3,
                        Fourth = 4
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AnonymousObjectCreationExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 45,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_body_at_maximum_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                class C
                {
                    object M()
                    {
                        return new { First = 1, Second = 2 };
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AnonymousObjectCreationExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 44,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_overlong_compact_body_expands_in_one_step_at_host_line_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                class C
                {
                    object M()
                    {
                        return ↓new { First = 1, Second = 2 }↑;
                    }
                }
                """,
                """
                class C
                {
                    object M()
                    {
                        return new
                        {
                            First = 1,
                            Second = 2
                        };
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AnonymousObjectCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joinable_unary_break_in_compact_threshold_places_members_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M(int alphaBetaGamma, int deltaEpsilonZeta, int etaThetaIota)
                    {
                        var obj ↓= new { A = -
                            alphaBetaGamma, B = deltaEpsilonZeta, C = etaThetaIota }↑;
                    }
                }
                """,
                """
                class C
                {
                    void M(int alphaBetaGamma, int deltaEpsilonZeta, int etaThetaIota)
                    {
                        var obj =
                            new
                            {
                                A = -alphaBetaGamma,
                                B = deltaEpsilonZeta,
                                C = etaThetaIota
                            };
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AnonymousObjectCreationExpressionSyntax),
            typeof(ArrowExpressionClauseSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 32,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_joinable_unary_break_in_member_expands_body_without_chopping_call_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                class C
                {
                    static bool F(int a, int b)
                        => false;

                    object M(int a, int b) =>
                        ↓new { A = !
                            F(a + 1, b + 2) }↑;
                }
                """,
                """
                class C
                {
                    static bool F(int a, int b)
                        => false;

                    object M(int a, int b) =>
                        new
                        {
                            A = !F(a + 1, b + 2)
                        };
                }
                """
            );
}

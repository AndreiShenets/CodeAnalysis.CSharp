using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConditionalExpression;

public class WidthTests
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
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_syntax_width_over_fifty_chops_while_exactly_fifty_stays_inline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isReady, int firstAvailableValue, int fallbackValueNamed, int fallbackValueNamedX)
                {
                    var fifty =
                        isReady ? firstAvailableValue : fallbackValueNamed;

                    var fiftyOne =
                        ↓isReady ? firstAvailableValue : fallbackValueNamedX↑;
                }
            }
            """,
            """
            class C
            {
                void M(bool isReady, int firstAvailableValue, int fallbackValueNamed, int fallbackValueNamedX)
                {
                    var fifty =
                        isReady ? firstAvailableValue : fallbackValueNamed;

                    var fiftyOne =
                        isReady
                            ? firstAvailableValue
                            : fallbackValueNamedX;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ConditionalExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 39
        )
    ]
    public Task No_diagnostic_for_full_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(39)
            .VerifyAsync(
                """
                class C
                {
                    bool isEnabled;
                    int first;
                    int second;

                    void M()
                    {
                        var label =
                            isEnabled ? first : second;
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
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 38
        )
    ]
    public Task Fix_over_width_chops_whole_conditional() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                class C
                {
                    bool isEnabled;
                    int first;
                    int second;

                    void M()
                    {
                        var label =
                            ↓isEnabled ? first : second↑;
                    }
                }
                """,
                """
                class C
                {
                    bool isEnabled;
                    int first;
                    int second;

                    void M()
                    {
                        var label =
                            isEnabled
                                ? first
                                : second;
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
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joinable_unary_break_in_compact_threshold_places_branches_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    int M(bool flagAlphaBeta, int deltaEpsilonZeta, int etaThetaIotaXYZ)
                    {
                        int x ↓= !
                            flagAlphaBeta ? deltaEpsilonZeta : etaThetaIotaXYZ↑;

                        return x;
                    }
                }
                """,
                """
                class C
                {
                    int M(bool flagAlphaBeta, int deltaEpsilonZeta, int etaThetaIotaXYZ)
                    {
                        int x =
                            !flagAlphaBeta
                                ? deltaEpsilonZeta
                                : etaThetaIotaXYZ;

                        return x;
                    }
                }
                """
            );
}

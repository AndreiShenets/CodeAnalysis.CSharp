using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BinaryExpression;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 28
    )]
    public Task No_diagnostic_for_full_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                class C
                {
                    bool isA;
                    bool isB;
                    bool isC;

                    void M()
                    {
                        var ok = isA && isB;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 28
    )]
    public Task Fix_over_width_chops_whole_unit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                class C
                {
                    bool isA;
                    bool isB;
                    bool isC;

                    void M()
                    {
                        var ok =
                            ↓isA && isB && isC↑;
                    }
                }
                """,
                """
                class C
                {
                    bool isA;
                    bool isB;
                    bool isC;

                    void M()
                    {
                        var ok =
                            isA
                            && isB
                            && isC;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Multiple,
        MaxLineLength = 24
    )]
    public Task Fix_over_width_chops_whole_unit_of_mixed_kinds() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C
                {
                    bool isA;
                    bool isB;
                    bool isC;

                    void M()
                    {
                        var ok =
                            ↓isA && isB || isC↑;
                    }
                }
                """,
                """
                class C
                {
                    bool isA;
                    bool isB;
                    bool isC;

                    void M()
                    {
                        var ok =
                            isA
                            && isB
                            || isC;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(ReturnStatementSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Multiple
    )]
    public Task Fix_overwidth_very_long_operator_chain_chops_without_overflowing_the_stack() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            $$"""
            class C
            {
                int M(int a)
                {
                    return ↓{{Operands(" + ")}}↑;
                }
            }
            """,
            $$"""
            class C
            {
                int M(int a)
                {
                    return {{Operands("\n            + ")}};
                }
            }
            """
        );

    private static string Operands(string separator) => string.Join(separator, Enumerable.Repeat("a", 1500));

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(WhenClauseSyntax),
        AssertionKind.Fix,
        Trigger.JoinableBreak,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_joinable_unary_break_in_compact_threshold_places_operands_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    int M(int x, bool alphaBetaGamma, bool deltaEpsilonZeta, bool etaThetaIotaXY) =>
                        ↓x switch
                        {
                            1 when !
                                alphaBetaGamma && deltaEpsilonZeta && etaThetaIotaXY => 1,
                            _ => 0
                        }↑;
                }
                """,
                """
                class C
                {
                    int M(int x, bool alphaBetaGamma, bool deltaEpsilonZeta, bool etaThetaIotaXY) =>
                        x switch
                        {
                            1
                                when
                                    !alphaBetaGamma
                                    && deltaEpsilonZeta
                                    && etaThetaIotaXY
                                => 1,

                            _ => 0
                        };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(IfStatementSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 34
    )]
    public Task Fix_joinable_operand_break_measures_the_unit_as_joined() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                class C
                {
                    void M(object o)
                    {
                        ↓if (o is Base
                            <int> b && b != null) { }↑
                    }

                    class Base<T> { }
                }
                """,
                """
                class C
                {
                    void M(object o)
                    {
                        if (o is Base<int> b
                            && b != null
                        )
                        { }
                    }

                    class Base<T> { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.CompactExpansionThreshold,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_when_single_comparison_exceeds_50_under_max_line_length() =>
        StructuralHonestyAnalyzer.CreateTest()
            .VerifyAsync(
                """
                using System.Text;

                class C
                {
                    bool Matches(Encoding encoding, string charset) =>
                        encoding.CodePage == Encoding.UTF8.CodePage
                        && (encoding.GetPreamble().Length > 0) == (charset == "utf-8-bom");
                }
                """
            );
}

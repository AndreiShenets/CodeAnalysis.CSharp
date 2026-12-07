using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BinaryPattern;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(BinaryPatternSyntax),
            typeof(SwitchExpressionArmSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 24,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_full_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C
                {
                    string M(int x) =>
                        x switch
                        {
                            > 0 and < 10
                                => "a",

                            _ => "b"
                        };
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BinaryPatternSyntax),
            typeof(SwitchExpressionArmSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 23,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_over_width_chops_whole_unit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(23)
            .VerifyAsync(
                """
                class C
                {
                    string M(int x) =>
                        x switch
                        {
                            ↓> 0 and < 10↑
                                => "a",

                            _ => "b"
                        };
                }
                """,
                """
                class C
                {
                    string M(int x) =>
                        x switch
                        {
                            > 0
                            and < 10
                                => "a",

                            _ => "b"
                        };
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BinaryPatternSyntax),
            typeof(IsPatternExpressionSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joinable_unary_break_in_compact_threshold_places_operands_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    const ↓int AlphaBetaGamma = 1, DeltaEpsilonZeta = 2, EtaThetaIota = 3↑;

                    bool M(int value) ↓=> value is -
                        AlphaBetaGamma or DeltaEpsilonZeta or EtaThetaIota↑;
                }
                """,
                """
                class C
                {
                    const int AlphaBetaGamma = 1,
                        DeltaEpsilonZeta = 2,
                        EtaThetaIota = 3;

                    bool M(int value) =>
                        value
                            is -AlphaBetaGamma
                            or DeltaEpsilonZeta
                            or EtaThetaIota;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BinaryPatternSyntax),
            typeof(IsPatternExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 28
        )
    ]
    public Task Fix_joinable_operand_break_measures_the_unit_as_joined() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                class C
                {
                    bool M(object o) =>
                        ↓o is Base
                            <int> or null↑;

                    class Base<T> { }
                }
                """,
                """
                class C
                {
                    bool M(object o) =>
                        o
                            is Base<int>
                            or null;

                    class Base<T> { }
                }
                """
            );
}

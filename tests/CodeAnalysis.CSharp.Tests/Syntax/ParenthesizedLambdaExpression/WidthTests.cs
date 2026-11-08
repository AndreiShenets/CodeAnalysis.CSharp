using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParenthesizedLambdaExpression;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Single
    )]
    public Task Fix_over_width_compact_arrow_body_moves_before_parameter_list_chops() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        System.Func<int, int> f =
                            ↓(int value) => value + 100000000↑;
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Func<int, int> f =
                            (int value)
                                => value + 100000000;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 45,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_for_compact_arrow_body_at_line_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        System.Func<int, int> f =
                            (int value) => value + 100000000;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ParenthesizedLambdaExpressionSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 37,
        Items = ItemCount.Empty
    )]
    public Task Fix_attribute_sequence_splits_for_width_before_arrow_body_moves() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(37)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        System.Func<int> f =
                            ↓[System.Obsolete] () => 0↑;
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Func<int> f =
                            [System.Obsolete]
                            () => 0;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ParenthesizedLambdaExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 38,
        Items = ItemCount.Empty
    )]
    public Task No_diagnostic_for_compact_attributed_lambda_at_line_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        System.Func<int> f =
                            [System.Obsolete] () => 0;
                    }
                }
                """
            );
}

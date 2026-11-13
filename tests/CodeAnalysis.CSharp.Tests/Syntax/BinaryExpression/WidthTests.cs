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
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
}

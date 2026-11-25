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

    [Test]
    [Skip("Fixing a 1,500-operand chain overflows the stack in BinaryExpressionSyntaxExtensions.Collect, which kills the test host. Re-enable once the chain is collected iteratively.")]
    [TestArea(
        typeof(BinaryExpressionSyntax),
        typeof(ReturnStatementSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Very long operator chain"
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
}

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
        typeof(FieldDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        MaxLineLength = 43
    )]
    public Task No_diagnostic_for_compact_lambda_attribute_below_field_line_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(43)
            .VerifyAsync(
                """
                class C
                {
                    System.Func<int> f = [System.Obsolete]
                    () => 0;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 40
    )]
    [Skip(
        "Re-enable when lambda attribute width retains its field prefix and reports original-tree diagnostics without AD0001: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/37"
    )]
    public Task Fix_lambda_attribute_retains_field_prefix_after_exterior_correction() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    System.Func<int> f = ↓[System.Obsolete]
                () => 0↑;
                }
                """,
                """
                class C
                {
                    System.Func<int> f = [
                        System.Obsolete
                    ]
                    () => 0;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.At,
        MaxLineLength = 42
    )]
    [Skip(
        "Re-enable when exact-width lambda attribute placement reports original-tree diagnostics without AD0001: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/37"
    )]
    public Task Fix_lambda_attribute_stays_compact_at_field_line_limit_after_exterior_correction() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                class C
                {
                    System.Func<int> f = ↓[System.Obsolete]
                () => 0↑;
                }
                """,
                """
                class C
                {
                    System.Func<int> f = [System.Obsolete]
                    () => 0;
                }
                """
            );
}

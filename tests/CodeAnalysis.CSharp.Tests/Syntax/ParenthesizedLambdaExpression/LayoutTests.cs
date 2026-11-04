using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParenthesizedLambdaExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable when lambda attribute placement reports original-tree diagnostics instead of AD0001: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/37"
    )]
    public Task Fix_parenthesized_lambda_sequence_preserves_first_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    System.Func<int> f = ↓[System.Diagnostics.DebuggerStepThrough]
                [System.Diagnostics.DebuggerNonUserCode] () => 0↑;
                }
                """,
                """
                class C
                {
                    System.Func<int> f = [System.Diagnostics.DebuggerStepThrough]
                    [System.Diagnostics.DebuggerNonUserCode]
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
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Preformatted multiline body, not an authored exterior break, triggers separation"
    )]
    [Skip(
        "Re-enable when multiline-lambda attribute placement reports original-tree diagnostics instead of AD0001: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/37"
    )]
    public Task Fix_multiline_lambda_body_splits_sequence_preserving_first_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    System.Func<int> f = ↓[System.Obsolete][System.Diagnostics.DebuggerStepThrough] () =>
                    {
                        return 0;
                    }↑;
                }
                """,
                """
                class C
                {
                    System.Func<int> f = [System.Obsolete]
                    [System.Diagnostics.DebuggerStepThrough]
                    () =>
                    {
                        return 0;
                    };
                }
                """
            );
}

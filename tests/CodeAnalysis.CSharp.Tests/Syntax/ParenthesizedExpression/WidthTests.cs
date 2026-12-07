using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParenthesizedExpression;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(ParenthesizedExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task No_diagnostic_for_overwidth_single_line_content_without_own_width_break() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    int M()
                    {
                        return (System.Environment.ProcessorCount);
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParenthesizedExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task Fix_overwidth_content_chopping_for_width_expands_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    string firstValue;
                    string secondValue;

                    int M()
                    {
                        return ↓(firstValue.Length + secondValue.Length)↑;
                    }
                }
                """,
                """
                class C
                {
                    string firstValue;
                    string secondValue;

                    int M()
                    {
                        return (
                            firstValue.Length
                            + secondValue.Length
                        );
                    }
                }
                """
            );
}

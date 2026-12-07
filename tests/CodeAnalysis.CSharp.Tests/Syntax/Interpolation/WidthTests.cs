using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Interpolation;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(InterpolationSyntax),
            typeof(InterpolatedStringExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task No_diagnostic_for_overwidth_single_line_expression_without_own_width_break() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    string M()
                    {
                        return $"Count {System.Environment.ProcessorCount}";
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(InterpolationSyntax),
            typeof(InterpolatedStringExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task Fix_overwidth_expression_chopping_for_width_expands_interpolation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    string firstValue;
                    string secondValue;

                    string M()
                    {
                        return $"Sum ↓{firstValue.Length + secondValue.Length}↑";
                    }
                }
                """,
                """
                class C
                {
                    string firstValue;
                    string secondValue;

                    string M()
                    {
                        return $"Sum {
                            firstValue.Length
                            + secondValue.Length
                        }";
                    }
                }
                """
            );
}

#pragma warning disable RSEXPERIMENTAL006 // UnsafeExpressionSyntax is a preview Roslyn API.

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.UnsafeExpression;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(UnsafeExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 30
        )
    ]
    public Task No_diagnostic_for_overwidth_single_line_content_without_own_width_break() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithLanguageVersion(LanguageVersion.Preview)
            .WithAllowUnsafe()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    int* pointerToValue;

                    int M()
                    {
                        return unsafe (*pointerToValue);
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnsafeExpressionSyntax),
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
            .WithLanguageVersion(LanguageVersion.Preview)
            .WithAllowUnsafe()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    int* firstPointerValue;
                    int* secondPointerValue;

                    int M()
                    {
                        return ↓unsafe (*firstPointerValue + *secondPointerValue)↑;
                    }
                }
                """,
                """
                class C
                {
                    int* firstPointerValue;
                    int* secondPointerValue;

                    int M()
                    {
                        return unsafe (
                            *firstPointerValue
                            + *secondPointerValue
                        );
                    }
                }
                """
            );
}

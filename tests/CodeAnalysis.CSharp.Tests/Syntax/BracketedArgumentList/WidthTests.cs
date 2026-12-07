using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BracketedArgumentList;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(BracketedArgumentListSyntax),
            typeof(ElementAccessExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            Items = ItemCount.Multiple,
            MaxLineLength = 35
        )
    ]
    public Task No_diagnostic_for_full_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                class C
                {
                    int[,] grid;
                    int first;
                    int second;

                    int M()
                    {
                        return grid[first, second];
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BracketedArgumentListSyntax),
            typeof(ElementAccessExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 34
        )
    ]
    public Task Fix_full_line_one_above_limit_chops_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                class C
                {
                    int[,] grid;
                    int first;
                    int second;

                    int M()
                    {
                        return grid↓[first, second]↑;
                    }
                }
                """,
                """
                class C
                {
                    int[,] grid;
                    int first;
                    int second;

                    int M()
                    {
                        return grid[
                            first,
                            second
                        ];
                    }
                }
                """
            );
}

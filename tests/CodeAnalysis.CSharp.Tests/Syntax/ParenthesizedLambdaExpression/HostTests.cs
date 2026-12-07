using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParenthesizedLambdaExpression;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ParenthesizedLambdaExpressionSyntax),
            typeof(AssignmentExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 28,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_assignment_split_precedes_lambda_arrow_move_on_embedded_statement_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                class C
                {
                    System.Func<int, int> f;

                    void M()
                    {
                        if (true)
                            ↓f = (int x) => x↑;
                    }
                }
                """,
                """
                class C
                {
                    System.Func<int, int> f;

                    void M()
                    {
                        if (true)
                            f =
                                (int x)
                                    => x;
                    }
                }
                """
            );
}

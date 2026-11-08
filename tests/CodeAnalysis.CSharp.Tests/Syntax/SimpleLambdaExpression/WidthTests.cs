using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SimpleLambdaExpression;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(SimpleLambdaExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_for_over_width_arrow_body_after_narrow_parameter() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    System.Func<int, int> f =
                        x => x + x + x + 1000000000;
                }
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InvocationExpression;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(InvocationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant
    )]
    public Task Fix_predicted_lambda_body_expansion_places_value_and_arguments_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static int N(System.Func<int> f) => 0;

                void M()
                {
                    int value ↓= N(() => { return 0; })↑;
                }
            }
            """,
            """
            class C
            {
                static int N(System.Func<int> f) => 0;

                void M()
                {
                    int value =
                        N(
                            () =>
                            {
                                return 0;
                            }
                        );
                }
            }
            """
        );
}

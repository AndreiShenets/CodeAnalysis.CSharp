using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConditionalAccessExpression;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(ConditionalAccessExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 20
    )]
    public Task Fix_width_chopped_receiver_call_places_conditional_hop_arguments_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    ↓C? M(int a, int b) => this;↑

                    C? N↓(int a, int b)↑ =>
                        M↓(a, b)↑?.M↓(a, b)↑;
                }
                """,
                """
                class C
                {
                    C? M(
                        int a,
                        int b
                    )
                        => this;

                    C? N(
                        int a,
                        int b
                    ) =>
                        M(
                            a,
                            b
                        )
                            ?.M(
                                a,
                                b
                            );
                }
                """
            );
}

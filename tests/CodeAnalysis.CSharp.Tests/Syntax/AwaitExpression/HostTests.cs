using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AwaitExpression;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(AwaitExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_equals_value_moves_await_with_predicted_multiline_operand_below_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Threading.Tasks;

            class C
            {
                async Task<int> M(Task<int> first, Task<int> second, Task<int> third, Task<int> fourth)
                {
                    var value ↓= await (first ?? second ?? third ?? fourth)↑;

                    return value;
                }
            }
            """,
            """
            using System.Threading.Tasks;

            class C
            {
                async Task<int> M(Task<int> first, Task<int> second, Task<int> third, Task<int> fourth)
                {
                    var value =
                        await (
                            first
                            ?? second
                            ?? third
                            ?? fourth
                        );

                    return value;
                }
            }
            """
        );
}

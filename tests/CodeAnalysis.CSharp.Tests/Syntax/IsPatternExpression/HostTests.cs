using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.IsPatternExpression;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(IsPatternExpressionSyntax),
        typeof(UnaryPatternSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_predicted_multiline_pattern_inside_not_moves_is_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(int x)
                {
                    return ↓x is not (> 0 and < 10 and not 3 and not 7)↑;
                }
            }
            """,
            """
            class C
            {
                bool M(int x)
                {
                    return x
                        is not (
                            > 0
                            and < 10
                            and not 3
                            and not 7
                        );
                }
            }
            """
        );
}

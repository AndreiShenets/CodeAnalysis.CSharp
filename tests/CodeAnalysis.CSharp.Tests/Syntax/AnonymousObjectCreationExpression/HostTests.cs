using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AnonymousObjectCreationExpression;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(AnonymousObjectCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Below,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Predicted expansion moves the creation below equals"
    )]
    public Task Fix_predicted_expansion_moves_creation_below_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object value ↓= new { First = 1, Second = 2, Third = 3, Fourth = 4 }↑;
            }
            """,
            """
            class C
            {
                object value =
                    new
                    {
                        First = 1,
                        Second = 2,
                        Third = 3,
                        Fourth = 4
                    };
            }
            """
        );
}

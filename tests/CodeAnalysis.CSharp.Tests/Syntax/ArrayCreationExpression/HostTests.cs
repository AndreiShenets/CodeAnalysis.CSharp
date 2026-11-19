using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArrayCreationExpression;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(ArrayCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "Inline = host sees the unjoined header"
    )]
    public Task Fix_joined_header_value_still_moves_below_inline_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[] value ↓= new
                    int[] { 1 }↑;
            }
            """,
            """
            class C
            {
                int[] value =
                    new int[] { 1 };
            }
            """
        );
}

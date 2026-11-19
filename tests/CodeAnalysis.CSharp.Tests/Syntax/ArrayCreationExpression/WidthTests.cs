using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArrayCreationExpression;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(ArrayCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Empty
    )]
    public Task No_diagnostic_for_overlong_creation_without_owned_width_reduction() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class VeryLongTypeNameForWidth
                {
                }

                class C
                {
                    object sized =
                        new VeryLongTypeNameForWidth[3];

                    object initializer =
                        new VeryLongTypeNameForWidth[] { };
                }
                """
            );
}

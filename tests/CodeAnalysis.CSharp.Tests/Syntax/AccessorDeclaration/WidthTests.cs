using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AccessorDeclaration;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(AccessorDeclarationSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 40
    )]
    [Skip(
        "Re-enable when unrelated property-prefix width no longer causes an accessor attribute diagnostic: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/145"
    )]
    public Task No_diagnostic_for_accessor_with_overlong_property_prefix() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                struct S
                {
                    int ExceptionallyLongPropertyName { [System.Obsolete] get => 0; }
                }
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TypeParameter;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(TypeParameterSyntax),
        typeof(TypeParameterListSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40
    )]
    [Skip(
        "Re-enable when attributed type-parameter exterior width initiates the required containing-list reduction: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/335"
    )]
    public Task Fix_type_parameter_exterior_shortens_nameof_before_descendant_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓struct S<[A(nameof(System.String))] T>
                { }↑

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """,
                """
                struct S<
                    [A(nameof(System.String))]
                    T
                >
                { }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );
}

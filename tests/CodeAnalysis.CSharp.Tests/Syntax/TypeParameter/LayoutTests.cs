using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TypeParameter;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(TypeParameterSyntax),
        typeof(TypeParameterListSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_multiline_variant_type_parameter_separates_attributes_without_rewriting_variance() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                interface I<
                    ↓[A] out
                  T↑
                >
                { }

                class AAttribute : System.Attribute { }
                """,
                """
                interface I<
                    [A]
                    out
                  T
                >
                { }

                class AAttribute : System.Attribute { }
                """
            );
}

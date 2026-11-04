using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConversionOperatorDeclaration;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ConversionOperatorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable when conversion-operator attribute placement reports original-tree diagnostics instead of AD0001: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/223"
    )]
    public Task Fix_multiline_conversion_separates_attributes_and_preserves_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete][System.CLSCompliant(false)] public static explicit operator int(C x)
                        => 0;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    public static explicit operator int(C x)
                        => 0;
                }
                """
            );
}

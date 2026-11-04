using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.OperatorDeclaration;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(OperatorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable when operator attribute placement reports original-tree diagnostics instead of AD0001: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/33"
    )]
    public Task Fix_multiline_operator_separates_attributes_and_preserves_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete][System.CLSCompliant(false)] public static C operator +(C x, C y)
                        => x;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    public static C operator +(C x, C y)
                        => x;
                }
                """
            );
}

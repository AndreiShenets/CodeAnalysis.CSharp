using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.IndexerDeclaration;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(IndexerDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable when indexer attribute placement reports original-tree diagnostics instead of AD0001: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/92"
    )]
    public Task Fix_multiline_indexer_header_preserves_unowned_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete][System.CLSCompliant(false)] public
                  int this[int i] => i;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    public
                  int this[int i] => i;
                }
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AccessorDeclaration;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(AccessorDeclarationSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable when get-accessor attribute placement reports original-tree diagnostics instead of AD0001: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/145"
    )]
    public Task Fix_accessor_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    int P
                    {
                        ↓[System.Obsolete][System.Diagnostics.DebuggerStepThrough]
                get => 0;↑
                    }
                }
                """,
                """
                class C
                {
                    int P
                    {
                        [System.Obsolete]
                        [System.Diagnostics.DebuggerStepThrough]
                        get => 0;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AccessorDeclarationSyntax),
        typeof(EventDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    [Skip(
        "Re-enable when add-accessor attribute placement reports original-tree diagnostics instead of AD0001: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/148"
    )]
    public Task Fix_multiline_accessor_splits_only_its_own_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    [System.Obsolete]
                    event System.Action E
                    {
                        ↓[System.Diagnostics.DebuggerStepThrough] add
                        { }↑
                        [System.Diagnostics.DebuggerStepThrough] remove { }
                    }
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    event System.Action E
                    {
                        [System.Diagnostics.DebuggerStepThrough]
                        add
                        { }
                        [System.Diagnostics.DebuggerStepThrough] remove { }
                    }
                }
                """
            );
}

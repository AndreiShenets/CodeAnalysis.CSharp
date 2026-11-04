using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.EventDeclaration;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(EventDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    [Skip(
        "Re-enable when multiline-event attribute placement reports original-tree diagnostics instead of AD0001: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/184"
    )]
    public Task Fix_multiline_event_splits_attribute_without_editing_preformatted_accessors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] event System.Action E
                    {
                        [System.Diagnostics.DebuggerStepThrough]
                        add
                        { }
                        [System.Diagnostics.DebuggerStepThrough] remove { }
                    }↑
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

    [Test]
    [TestArea(
        typeof(EventDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable when event attribute placement reports original-tree diagnostics instead of AD0001: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/184"
    )]
    public Task Fix_event_declaration_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete][System.CLSCompliant(false)]
                event System.Action E { add { } remove { } }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    event System.Action E { add { } remove { } }
                }
                """
            );
}

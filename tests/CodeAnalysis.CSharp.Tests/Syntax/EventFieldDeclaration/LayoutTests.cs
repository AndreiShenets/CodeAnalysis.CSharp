using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.EventFieldDeclaration;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(EventFieldDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable when event-field attribute placement reports original-tree diagnostics instead of AD0001: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/183"
    )]
    public Task Fix_event_field_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete][field: System.NonSerialized]
                event System.Action E;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [field: System.NonSerialized]
                    event System.Action E;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(EventFieldDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    [Skip(
        "Re-enable when a multiline event-field initializer permits original-tree attribute diagnostics without AD0001: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/183"
    )]
    public Task Fix_multiline_event_field_initializer_separates_attribute() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] event System.Action E = () =>
                        { };↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    event System.Action E = () =>
                        { };
                }
                """
            );
}

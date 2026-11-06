using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.EventFieldDeclaration;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(EventFieldDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 58
    )]
    public Task Fix_event_attribute_separation_precedes_lambda_attribute_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(58)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] event System.Action e = [System.Obsolete] () => { };↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    event System.Action e = [System.Obsolete] () => { };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(EventFieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 60,
        Items = ItemCount.Multiple
    )]
    public Task Fix_width_splits_attribute_sequence_without_expanding_short_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete][field: System.NonSerialized] event System.Action E;↑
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
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 40
    )]
    public Task No_diagnostic_for_overlong_modifier_event_and_declaration_line_without_attributes() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    public static event System.Action ExceptionallyLongUnbreakableEventName;
                }
                """
            );
}

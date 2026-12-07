using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.EventFieldDeclaration;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(EventFieldDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 58
        )
    ]
    public Task Fix_event_attribute_separation_precedes_lambda_attribute_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(EventFieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 60,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_width_splits_attribute_sequence_without_expanding_short_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
    [
        TestArea(
            typeof(EventFieldDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_declaration_start_moves_first_and_stops_when_event_line_fits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓public event System.Action Changed;↑

                    ↓event System.Action Opened;↑
                }
                """,
                """
                class C
                {
                    public event
                        System.Action Changed;

                    event
                        System.Action Opened;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(EventFieldDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 20,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_event_keyword_then_modifiers_move_right_to_left_one_by_one_until_header_lines_fit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                delegate void D();

                class C
                {
                    ↓public static event D E;↑

                    ↓protected internal static event D Changed;↑
                }
                """,
                """
                delegate void D();

                class C
                {
                    public static
                        event
                        D E;

                    protected
                        internal
                        static
                        event
                        D Changed;
                }
                """
            );
}

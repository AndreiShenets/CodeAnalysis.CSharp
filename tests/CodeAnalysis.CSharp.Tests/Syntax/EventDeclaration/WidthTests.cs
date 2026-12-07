using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.EventDeclaration;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(EventDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 48,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_attribute_sequence_split_satisfies_width_without_moving_compact_accessor_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(48)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete][System.CLSCompliant(false)] event System.Action E { add { } remove { } }↑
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

    [Test]
    [
        TestArea(
            typeof(EventDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 18,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_name_type_event_keyword_then_modifiers_move_right_to_left_until_header_lines_fit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(18)
            .VerifyAsync(
                """
                delegate void D();

                class C
                {
                    ↓private static event D VeryLongEventName
                    {
                        add { }
                        remove { }
                    }↑

                    ↓protected internal static event D E
                    {
                        add { }
                        remove { }
                    }↑
                }
                """,
                """
                delegate void D();

                class C
                {
                    private static
                        event
                        D
                        VeryLongEventName
                    {
                        add { }
                        remove { }
                    }

                    protected
                        internal
                        static
                        event
                        D
                        E
                    {
                        add { }
                        remove { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(EventDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 30
        )
    ]
    public Task Fix_moves_inline_specifier_and_identifier_together_and_stops_when_event_line_fits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                interface IObserver
                {
                    event System.Action E;
                }

                class C : IObserver
                {
                    ↓event System.Action IObserver.E
                    {
                        add { }
                        remove { }
                    }↑
                }
                """,
                """
                interface IObserver
                {
                    event System.Action E;
                }

                class C : IObserver
                {
                    event System.Action
                        IObserver.E
                    {
                        add { }
                        remove { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(EventDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 38
        )
    ]
    public Task Fix_joinable_type_argument_opener_break_chops_type_arguments_and_accessor_list_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                class C
                {
                    event System.↓Action
                        <int>↑ E ↓{ add { } remove { } }↑
                }
                """,
                """
                class C
                {
                    event System.Action<
                        int
                    > E
                    {
                        add { }
                        remove { }
                    }
                }
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.EventFieldDeclaration;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(EventFieldDeclarationSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_abstract_static_and_extern_event_forms() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I
            {
                static abstract event System.Action Created;
                static virtual event System.Action Opened;
                event System.Action Changed;
            }

            abstract class Base
            {
                public abstract event System.Action First;
                protected internal virtual event System.Action Third;
            }

            class Native
            {
                [event: System.Obsolete]
                static extern event System.Action Loaded;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(EventFieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_event_field_sequence_preserves_neighbor() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓[System.Obsolete][field: System.NonSerialized]
            event System.Action Changed;↑

                event System.Action Neighbor;
            }
            """,
            """
            class C
            {
                [System.Obsolete]
                [field: System.NonSerialized]
                event System.Action Changed;

                event System.Action Neighbor;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(EventFieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_multiline_declaration_separates_attribute_without_editing_child_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓[System.Obsolete] event System.Action Changed =
                    () => { };↑
            }
            """,
            """
            class C
            {
                [System.Obsolete]
                event System.Action Changed =
                    () => { };
            }
            """
        );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.EventDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(EventDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_accessor_list_and_authored_header_continuation() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                [System.Obsolete]
                public event System.Action Compact { add { } remove { } }

                public
                    event System.Action Separated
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
            typeof(StructDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_flat_header_continuations_place_and_expand_compact_accessor_list_at_nested_event_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class Outer
            {
                struct S
                {
                    ↓public

            static

                            event

            System.Action

            Changed { add { } remove { } }↑
                }
            }
            """,
            """
            class Outer
            {
                struct S
                {
                    public
                        static
                        event
                        System.Action
                        Changed
                    {
                        add { }
                        remove { }
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AccessorListSyntax),
            typeof(EventDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_preformatted_multiline_accessor_list_moves_intact_and_separates_only_event_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓[System.Obsolete][System.CLSCompliant(false)] public event System.Action E {
                    [System.Diagnostics.DebuggerStepThrough] add { }
                    remove { }
                }↑
            }
            """,
            """
            class C
            {
                [System.Obsolete]
                [System.CLSCompliant(false)]
                public event System.Action E
                {
                    [System.Diagnostics.DebuggerStepThrough] add { }
                    remove { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(EventDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_authored_attribute_break_splits_whole_sequence_and_reindents_header_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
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

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(EventDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_separated_identifiers_follow_specifier_start_and_moved_accessor_list_expands_at_event_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            interface I
            {
                event System.Action First;
                event System.Action Second;
            }

            class C : I
            {
                ↓event System.Action I.
            First { add { } remove { } }↑

                ↓event System.Action
                    I
                        .
            Second { add { } remove { } }↑
            }
            """,
            """
            interface I
            {
                event System.Action First;
                event System.Action Second;
            }

            class C : I
            {
                event System.Action I.
                    First
                {
                    add { }
                    remove { }
                }

                event System.Action
                    I
                        .
                        Second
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
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_missing_whitespace_at_header_and_accessor_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            #nullable enable
            using A = System.ObsoleteAttribute;
            using D = System.Action;

            class C
            {
                ↓[A]event D?E{ add { } remove { } }↑
            }
            """,
            """
            #nullable enable
            using A = System.ObsoleteAttribute;
            using D = System.Action;

            class C
            {
                [A] event D? E { add { } remove { } }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EventDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_at_header_and_accessor_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;
            using D = System.Action;

            interface I
            {
                event D E;
            }

            class C : I
            {
                ↓[A] 	[B(false)]  event  D  E  { add { } remove { } }↑

                ↓public  static  event  D  F  { add { } remove { } }↑

                ↓event D  I.  E { add { } remove { } }↑
            }
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;
            using D = System.Action;

            interface I
            {
                event D E;
            }

            class C : I
            {
                [A][B(false)] event D E { add { } remove { } }

                public static event D F { add { } remove { } }

                event D I.E { add { } remove { } }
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
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_type_break_keeps_compact_accessors_on_the_header_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    event System.↓Action
                        <int>↑ E { add { } remove { } }
                }
                """,
                """
                class C
                {
                    event System.Action<int> E { add { } remove { } }
                }
                """
            );
}

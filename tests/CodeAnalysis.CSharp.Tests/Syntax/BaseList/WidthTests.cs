using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BaseList;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_base_list_above_syntax_width_50_preserves_base_constructor_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            interface ILongMarkerForBaseListThresholdTest { }

            class Parent(int x, int y) { }

            class C()
                ↓: Parent(1, 2), ILongMarkerForBaseListThresholdTest↑
            { }
            """,
            """
            interface ILongMarkerForBaseListThresholdTest { }

            class Parent(int x, int y) { }

            class C()
                : Parent(1, 2),
                    ILongMarkerForBaseListThresholdTest
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            Items = ItemCount.Multiple,
            MaxLineLength = 43
        )
    ]
    public Task No_diagnostic_for_pair_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(43)
            .VerifyAsync(
                """
                interface I
                    : System.IDisposable, System.ICloneable
                { }
                """
            );

    // Collides with InterfaceDeclaration.WidthTests.Fix_section_placement_stops_before_base_list_movement.
    // That case moves constraints and leaves base entries intact; this one chops entries in an already-placed list.
    // Combining them would hide independent BaseList diagnostic ownership; metadata has no owned-boundary dimension.
    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 42,
            ExplicitUniqueAttribute = "BaseList-owned width chopping"
        )
    ]
    public Task Fix_pair_one_above_width_limit_chops_after_already_placed_colon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                interface I
                    ↓: System.IDisposable, System.ICloneable↑
                { }
                """,
                """
                interface I
                    : System.IDisposable,
                        System.ICloneable
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.At,
            Items = ItemCount.Multiple,
            MaxLineLength = 43,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_join_and_entry_indentation_precede_width_so_fitting_pair_stays_intact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(43)
            .VerifyAsync(
                """
                interface I
                    ↓:

                                    System.IDisposable, System.ICloneable↑
                { }
                """,
                """
                interface I
                    : System.IDisposable, System.ICloneable
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 43,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task Fix_width_includes_preserved_final_entry_suffix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(43)
            .VerifyAsync(
                """
                interface I
                    ↓: System.IDisposable, System.ICloneable↑ /* suffix */
                { }
                """,
                """
                interface I
                    : System.IDisposable,
                        System.ICloneable /* suffix */
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 32
        )
    ]
    public Task Fix_leading_colon_join_counts_exterior_record_terminator_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                interface ILongMarkerA { }
                interface ILongMarkerB { }

                record R
                    ↓:
                    ILongMarkerA, ILongMarkerB↑;
                """,
                """
                interface ILongMarkerA { }
                interface ILongMarkerB { }

                record R
                    : ILongMarkerA,
                        ILongMarkerB;
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            Items = ItemCount.Multiple,
            MaxLineLength = 43,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_overlong_exterior_comment_outside_base_list_lines() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(43)
            .VerifyAsync(
                """
                interface I
                    : System.IDisposable, System.ICloneable
                // This exterior comment is longer than the width limit and does not belong to the list.
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 20
        )
    ]
    public Task No_diagnostic_for_exhausted_single_nongeneric_entry() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                interface I
                    : System.Collections.IEnumerable
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 34
        )
    ]
    public Task Fix_entry_chopping_stops_before_primary_base_argument_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                interface ILongMarkerName { }

                class Parent(int x, int y) { }

                class C()
                    ↓: Parent(1, 2), ILongMarkerName↑
                { }
                """,
                """
                interface ILongMarkerName { }

                class Parent(int x, int y) { }

                class C()
                    : Parent(1, 2),
                        ILongMarkerName
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joinable_type_break_in_compact_threshold_places_entries_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface ILongInterfaceNameOne<T> { }

                interface ILongInterfaceNameTwo { }

                ↓class C : ILongInterfaceNameOne<int
                    []>, ILongInterfaceNameTwo { }↑
                """,
                """
                interface ILongInterfaceNameOne<T> { }

                interface ILongInterfaceNameTwo { }

                class C
                    : ILongInterfaceNameOne<int[]>,
                        ILongInterfaceNameTwo
                { }
                """
            );
}

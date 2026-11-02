using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BaseList;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_one_or_two_entries_through_local_length_50() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I :  System.IDisposable { }
            interface J : System.Collections.ICollection,System.ICloneable { }
            interface IG<T, U, V> { }
            interface K : IG<int, string, object>, System.ICloneable { }
            """
        );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_two_entries_at_local_length_51_without_line_width_pressure() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                interface I
                    ↓: System.Collections.ICollection, System.ICloneable↑
                { }
                """,
                """
                interface I
                    : System.Collections.ICollection,
                    System.ICloneable
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Fitting leading continuation after multiline header"
    )]
    public Task No_diagnostic_for_fitting_leading_pair_after_multiline_header() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            public
                interface I
                : System.IDisposable, System.ICloneable
            { }
            """
        );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Canonical chopped entries with inline or trailing colon"
    )]
    public Task No_diagnostic_for_canonical_chopped_entries_and_trailing_colon() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I
                : System.IDisposable,
                System.ICloneable,
                System.IComparable
            { }

            interface J :
                System.IDisposable,
                System.ICloneable
            { }
            """
        );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine,
        ExplicitUniqueAttribute = "Leading colon joins first entry before classification"
    )]
    public Task Fix_leading_colon_joins_first_entry_before_multiline_classification() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(BaseListSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Trailing colon preserves first-entry separation"
    )]
    public Task Fix_trailing_colon_separation_chops_fitting_pair_without_joining_first_entry() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                interface I ↓:
                    System.IDisposable, System.ICloneable↑
                { }
                """,
                """
                interface I :
                    System.IDisposable,
                    System.ICloneable
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine,
        ExplicitUniqueAttribute = "Entry-comma join retains authored multiline shape"
    )]
    public Task Fix_unguarded_comma_joins_entry_but_does_not_collapse_multiline_pair() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                interface I
                    ↓: System.IDisposable

                    , System.ICloneable↑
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
    [TestArea(
        typeof(BaseListSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine,
        ExplicitUniqueAttribute = "Colon guard prevents first-entry join"
    )]
    public Task Fix_colon_guard_prevents_join_and_chops_fitting_pair_at_flat_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                interface I
                    ↓: // colon

                System.IDisposable, System.ICloneable↑
                { }
                """,
                """
                interface I
                    : // colon
                    System.IDisposable,
                    System.ICloneable
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine,
        ExplicitUniqueAttribute = "Entry guard prevents comma join"
    )]
    public Task Fix_protected_comma_stays_separate_and_next_entry_uses_same_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                interface I
                    ↓: System.IDisposable // entry

                // comma
                  , System.ICloneable↑
                { }
                """,
                """
                interface I
                    : System.IDisposable // entry
                    // comma
                    ,
                    System.ICloneable
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Multiline entry triggers sibling chopping without interior edits"
    )]
    public Task Fix_multiline_entry_chops_whole_sequence_without_shifting_child_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                interface I
                    ↓: System.IDisposable, System.Collections.Generic.IEnumerable<
                        int
                    >↑
                { }
                """,
                """
                interface I
                    : System.IDisposable,
                    System.Collections.Generic.IEnumerable<
                        int
                    >
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task No_diagnostic_for_multiline_final_entry_exterior_comment_without_entry_chopping() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I
                : System.IDisposable, System.ICloneable /* exterior
             unchanged */
            { }
            """
        );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.MultipleBlankLines,
        Trivia = TriviaKind.BlockComment,
        ExplicitUniqueAttribute = "Owned gaps exclude final-entry exterior and following constraints"
    )]
    public Task Fix_owned_gaps_preserves_final_entry_comment_and_following_constraint() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                interface I<T>
                    ↓: System.IDisposable,


                System.ICloneable↑ /* exterior */
                    where T : class
                { }
                """,
                """
                interface I<T>
                    : System.IDisposable,
                    System.ICloneable /* exterior */
                    where T : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.Directive | TriviaKind.DisabledText,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_owned_boundaries_around_directives_preserves_disabled_branch() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                interface I
                    ↓:

                #if true

                System.IDisposable

                #else
                  disabled branch

                #endif

                , System.ICloneable↑
                { }
                """,
                """
                interface I
                    :
                #if true
                    System.IDisposable
                #else
                  disabled branch

                #endif
                    ,
                    System.ICloneable
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(BaseListSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Nested continued declaration retains flat declaration-plus-one entries"
    )]
    public Task Fix_nested_continued_name_does_not_add_another_entry_indentation_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class Outer
                {
                    public interface
                        Inner
                        ↓: System.IDisposable,
                            System.ICloneable↑
                    { }
                }
                """,
                """
                class Outer
                {
                    public interface
                        Inner
                        : System.IDisposable,
                        System.ICloneable
                    { }
                }
                """
            );
}

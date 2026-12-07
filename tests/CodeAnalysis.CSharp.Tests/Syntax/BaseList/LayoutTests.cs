using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BaseList;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task No_diagnostic_for_one_or_two_entries_through_local_length_50() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I : System.IDisposable { }

            interface ICloneableMarker { }

            interface J
                : System.Collections.ICollection, ICloneableMarker /* exterior
             unchanged */
            { }

            interface IG<T, U, V> { }

            interface K
                : IG<int, string, object>, System.ICloneable
            { }

            public
                interface L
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
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_two_entries_at_local_length_51_without_line_width_pressure() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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

    // Collides with InterfaceDeclaration.LayoutTests.Fix_whole_multiline_base_list_moves_without_changing_entry_interiors.
    // That case moves the whole list; this one preserves its start and formats entry boundaries.
    // Combining them would hide independent BaseList diagnostic ownership; metadata has no owned-boundary dimension.
    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            ExplicitUniqueAttribute = "BaseList-owned entry layout after continued name"
        )
    ]
    public Task Fix_continued_name_rebases_entries_for_both_colon_positions() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface A { }
                interface B { }

                class Outer
                {
                    public interface
                        Inner ↓:
                            A, B↑
                    { }

                    public interface
                        Leading
                            ↓: A,
                        B↑
                    { }
                }
                """,
                """
                interface A { }
                interface B { }

                class Outer
                {
                    public interface
                        Inner :
                            A,
                            B
                    { }

                    public interface
                        Leading
                            : A,
                                B
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.MultipleBlankLines,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task Fix_unguarded_comma_joins_keeping_list_inline_without_editing_following_constraint() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I<T>
                    ↓: System.IDisposable


                    , System.ICloneable↑ /* exterior */
                    where T : class
                { }
                """,
                """
                interface I<T>
                    : System.IDisposable, System.ICloneable /* exterior */
                    where T : class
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
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_guarded_colon_and_comma_boundaries_preserve_separation_at_flat_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I
                    ↓: // base

                System.IDisposable, System.ICloneable↑
                { }

                interface J
                    ↓: System.IDisposable // entry

                // comma
                  , System.ICloneable↑
                { }
                """,
                """
                interface I
                    : // base
                        System.IDisposable,
                        System.ICloneable
                { }

                interface J
                    : System.IDisposable // entry
                        // comma
                        ,
                        System.ICloneable
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(SimpleBaseTypeSyntax),
            typeof(BaseListSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_multiline_base_entry_moves_without_shifting_delegated_type_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I
                    ↓: System.IDisposable, System // namespace
                        .ICloneable↑
                { }
                """,
                """
                interface I
                    : System.IDisposable,
                        System // namespace
                            .ICloneable
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_after_colon_and_around_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            interface A { }

            interface B { }

            interface C ↓:A,B↑ { }
            """,
            """
            interface A { }

            interface B { }

            interface C : A, B { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(BaseListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_after_colon_and_around_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            interface A { }

            interface B { }

            interface C ↓:	 A ,  B↑ { }
            """,
            """
            interface A { }

            interface B { }

            interface C : A, B { }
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
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_array_type_break_keeps_base_list_on_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class B<T> { }

                class C : B<↓int
                    []↑> { }
                """,
                """
                class B<T> { }

                class C : B<int[]> { }
                """
            );
}

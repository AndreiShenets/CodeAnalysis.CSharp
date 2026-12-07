using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AccessorList;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(AccessorListSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_fitting_compact_lists() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public int Value { get; init; }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AccessorListSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_compact_list_starting_on_its_own_line_expands_at_its_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int Value
                ↓{ get; init; }↑
            }
            """,
            """
            class C
            {
                public int Value
                {
                    get;
                    init;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AccessorListSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_authored_multiline_single_accessor_trims_brace_edges_and_uses_structural_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int P
                ↓{


            get;


                        }↑
            }
            """,
            """
            class C
            {
                public int P
                {
                    get;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AccessorListSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_authored_multiline_list_preserves_blank_line_between_single_line_accessors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int P
                ↓{ get;

            private set;
                }↑
            }
            """,
            """
            class C
            {
                public int P
                {
                    get;

                    private set;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AccessorListSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_accessor_chops_list_without_rewriting_preformatted_arrow_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int P
                ↓{ get => 0; set =>
                        System.GC.KeepAlive(value); }↑
            }
            """,
            """
            class C
            {
                public int P
                {
                    get => 0;
                    set =>
                        System.GC.KeepAlive(value);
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
            Items = ItemCount.Multiple,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_accessor_starts_preserves_authored_grouping_and_preformatted_block_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public event System.Action E
                ↓{
            add
                    {
                        System.GC.KeepAlive(value);
                    }


                            remove { }
                }↑
            }
            """,
            """
            class C
            {
                public event System.Action E
                {
                    add
                    {
                        System.GC.KeepAlive(value);
                    }


                    remove { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AccessorListSyntax),
            typeof(PropertyDeclarationSyntax),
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
    public Task Fix_list_boundaries_keep_trailing_comments_and_indent_standalone_comments_inside_braces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int P
                ↓{ // opener

            get; // getter
            // setter
            set;

            // closer
                        }↑
            }
            """,
            """
            class C
            {
                public int P
                { // opener
                    get; // getter
                    // setter
                    set;
                    // closer
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AccessorListSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_inside_compact_accessor_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int P ↓{get;init;}↑
            }
            """,
            """
            class C
            {
                public int P { get; init; }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AccessorListSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_inside_compact_accessor_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int P ↓{	 get;  init;  }↑
            }
            """,
            """
            class C
            {
                public int P { get; init; }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AccessorListSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_compact_list_expands_in_one_pass_when_an_accessor_block_will_expand() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓int P { get { return 1; } }↑
            }
            """,
            """
            class C
            {
                int P
                {
                    get
                    {
                        return 1;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AccessorListSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_attributed_accessor_expands_list_and_places_accessor_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                using System.Runtime.CompilerServices;

                class C
                {
                    private int value;

                    ↓public int Value { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => value; }↑
                }
                """,
                """
                using System.Runtime.CompilerServices;

                class C
                {
                    private int value;

                    public int Value
                    {
                        [MethodImpl(MethodImplOptions.AggressiveInlining)]
                        get => value;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AccessorListSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_unary_break_keeps_accessor_list_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    int P { get => ↓-
                        1↑; }
                }
                """,
                """
                class C
                {
                    int P { get => -1; }
                }
                """
            );
}

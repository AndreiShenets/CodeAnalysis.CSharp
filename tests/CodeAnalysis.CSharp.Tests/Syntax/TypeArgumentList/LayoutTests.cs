using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TypeArgumentList;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_short_inline_lists_regardless_of_entry_count() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                System.Tuple<int> one;
                System.Tuple<int, int, int, int, int, int, int> many;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task No_diagnostic_for_canonical_single_entry_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                System.Tuple<
                    int
                > value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task No_diagnostic_for_multiline_exterior_content() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                /* preceding
                 * explanation */
                System.Tuple<int, long> value; /* following
                   explanation */
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task No_diagnostic_for_inline_comments_without_physical_breaks() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                System.Tuple< /* opener */ int /* entry */, long /* end */ > value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task No_diagnostic_for_canonical_list_with_comment_guarded_tuple_entry() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                System.Tuple<
                    (int First, /* opaque */  int Second),
                    long
                > value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_single_entry_physical_multiline_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Tuple↓<int
                >↑ value;
            }
            """,
            """
            class C
            {
                System.Tuple<
                    int
                > value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_owned_gaps_and_whitespace_only_comma_join_before_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Tuple↓<


            int

               , long,

            string

                >↑ value;
            }
            """,
            """
            class C
            {
                System.Tuple<
                    int,
                    long,
                    string
                > value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_comma_join_removes_the_lists_only_break_and_keeps_it_inline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Tuple↓<int
                , long>↑ value;
            }
            """,
            """
            class C
            {
                System.Tuple<int, long> value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_boundary_comments_select_entry_comma_and_closer_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Tuple↓<  // opener


            // first
            int  /* entry */

            /* comma */ , // separator

            /* second */ long   // last

                // closer

                >↑ value;
            }
            """,
            """
            class C
            {
                System.Tuple<  // opener
                    // first
                    int  /* entry */
                    /* comma */
                    , // separator
                    /* second */
                    long   // last
                    // closer
                > value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            ExplicitUniqueAttribute = "Multiline delegated entry moves its start only"
        )
    ]
    public Task Fix_multiline_entry_interior_triggers_shape_and_moves_entry_start_only() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Tuple↓<long, (
                        int First,
                        int Second
                    )>↑ value;
            }
            """,
            """
            class C
            {
                System.Tuple<
                    long,
                    (
                        int First,
                        int Second
                    )
                > value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            ExplicitUniqueAttribute = "Nested multiline lists use their own entry-relative baselines"
        )
    ]
    public Task Fix_nested_multiline_lists_use_their_own_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Collections.Generic.Dictionary↓<int,
            System.Collections.Generic.List<string
            >>↑ value;
            }
            """,
            """
            class C
            {
                System.Collections.Generic.Dictionary<
                    int,
                    System.Collections.Generic.List<
                        string
                    >
                > value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(GenericNameSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_list_baselines_follow_protected_detached_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.↓Tuple // type
            <int,
            long>↑ value;
            }
            """,
            """
            class C
            {
                System.Tuple // type
                    <
                        int,
                        long
                    > value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(TypeOfExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_canonical_inline_omitted_lists() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                System.Type empty = typeof(System.Collections.Generic.List<>);
                System.Type pair = typeof(System.Tuple<,>);
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(TypeOfExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_unprotected_omitted_interiors_collapse_preserving_arity() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Type empty =
                    typeof(System.Collections.Generic.List↓<
                    >↑);

                System.Type triple =
                    typeof(System.Tuple↓<
                        ,
                        ,
                    >↑);

                System.Type nested =
                    typeof(System.Collections.Generic.Dictionary↓<
            ,
            >↑.KeyCollection);
            }
            """,
            """
            class C
            {
                System.Type empty =
                    typeof(System.Collections.Generic.List<>);

                System.Type triple =
                    typeof(System.Tuple<,,>);

                System.Type nested =
                    typeof(System.Collections.Generic.Dictionary<,>.KeyCollection);
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(TypeOfExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_comment_protects_the_whole_omitted_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Type type =
                    ↓typeof(System.Tuple<, // slot
            ,>)↑;
            }
            """,
            """
            class C
            {
                System.Type type =
                    typeof(
                        System.Tuple<
                            , // slot
                            ,
                        >
                    );
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(TypeOfExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task Fix_standalone_comment_before_comma_free_omitted_closer_uses_entry_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Type type =
                    ↓typeof(System.Collections.Generic.List<
            /* slot */
                        >)↑;
            }
            """,
            """
            class C
            {
                System.Type type =
                    typeof(
                        System.Collections.Generic.List<
                            /* slot */
                        >
                    );
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            ExplicitUniqueAttribute = "entry break joins"
        )
    ]
    public Task Fix_list_stays_compact_when_its_only_break_joins_inside_an_entry() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Collections.Generic.List<↓int
                    []↑> value;
            }
            """,
            """
            class C
            {
                System.Collections.Generic.List<int[]> value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(GenericNameSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_after_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Tuple↓<int,long>↑ value;
                System.Type open = typeof(System.Tuple<,>);
                System.Type single = typeof(System.Collections.Generic.List<>);
            }
            """,
            """
            class C
            {
                System.Tuple<int, long> value;
                System.Type open = typeof(System.Tuple<,>);
                System.Type single = typeof(System.Collections.Generic.List<>);
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(GenericNameSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_delimiters_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Tuple↓< int ,  long	>↑ value;
                System.Type open = typeof(System.Tuple↓< , >↑);
                System.Type single = typeof(System.Collections.Generic.List↓< >↑);
            }
            """,
            """
            class C
            {
                System.Tuple<int, long> value;
                System.Type open = typeof(System.Tuple<,>);
                System.Type single = typeof(System.Collections.Generic.List<>);
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeArgumentListSyntax),
            typeof(GenericNameSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_opener_after_guarded_qualified_name_places_entries_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    System // c
                        .↓Tuple // type
                        <
                        int>↑ value;
                }
                """,
                """
                class C
                {
                    System // c
                        .Tuple // type
                            <
                                int
                            > value;
                }
                """
            );
}

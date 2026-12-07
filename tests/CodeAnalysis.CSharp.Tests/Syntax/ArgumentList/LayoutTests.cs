using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArgumentList;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(InvocationExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task No_diagnostic_for_short_lists_with_comment_protected_gaps() =>
        StructuralHonestyAnalyzer.CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                System.Console.WriteLine(  /* format */ "{0}{1}{2}", 1, 2, 3);
                System.Console.WriteLine();
                System.Console.WriteLine(  /* reserved */  );
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(InvocationExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_authored_multiline_nonempty_list() =>
        StructuralHonestyAnalyzer.CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                System.Console.WriteLine(
                    "{0}",
                    1
                );
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(InvocationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_partial_chopping_trims_owned_gaps_and_joins_whitespace_separated_comma() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                System.Math.Max↓(

                    System.Math.Min(
                        1,
                        2
                    )

                    ,


                3

                    )↑;
                """,
                """
                System.Math.Max(
                    System.Math.Min(
                        1,
                        2
                    ),
                    3
                );
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(InvocationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia =
                TriviaKind.LineComment
                | TriviaKind.BlockComment
                | TriviaKind.MultilineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_owned_comment_boundaries_select_entry_comma_and_closer_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                System.Console.WriteLine↓(/* opener */
                // format
                "{0}{1}" // format tail

                , 1

                /* separator */ , 2 /* trailing
                 unchanged */

                    // closer
                    )↑;
                """,
                """
                System.Console.WriteLine(/* opener */
                    // format
                    "{0}{1}" // format tail
                    ,
                    1
                    /* separator */
                    ,
                    2 /* trailing
                 unchanged */
                    // closer
                );
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(InvocationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_whitespace_only_empty_list_joins_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                System.Console.WriteLine↓(


                    )↑;
                """,
                """
                System.Console.WriteLine();
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(ImplicitObjectCreationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_guarded_empty_list_indents_comment_inside_without_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    object value =
                        new↓(

                            // reserved

                             )↑;
                }
                """,
                """
                class C
                {
                    object value =
                        new(
                            // reserved
                        );
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(InvocationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_multiline_argument_chops_list_and_aligns_raw_string_with_moved_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """"
                System.Console.WriteLine↓("""
                  first

                  last
                  """)↑;
                """",
                """"
                System.Console.WriteLine(
                    """
                    first

                    last
                    """
                );
                """"
            );

    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(InvocationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_hop_list_chops_when_its_argument_chain_has_two_call_segments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C Settings => this;
                C FilterBy(int value) => this;
                C FilterBy(C other) => this;
                C OrderBy(int value) => this;

                void M(C items, C other, int value)
                {
                    var plain = items.FilterBy(other.Settings.OrderBy(value));
                    var named ↓= items.FilterBy(nameof(other.Settings).Trim().Length)↑;

                    var single =
                        items.FilterBy↓(other.FilterBy(value).OrderBy(value))↑;

                    var nested =
                        items
                            .FilterBy↓(other.FilterBy(value).OrderBy(value))↑
                            .OrderBy(value);

                    var authored =
                        items.FilterBy(
                            other.FilterBy(value)
                                .OrderBy(value)
                        );
                }
            }
            """,
            """
            class C
            {
                C Settings => this;
                C FilterBy(int value) => this;
                C FilterBy(C other) => this;
                C OrderBy(int value) => this;

                void M(C items, C other, int value)
                {
                    var plain = items.FilterBy(other.Settings.OrderBy(value));

                    var named =
                        items.FilterBy(
                            nameof(other.Settings).Trim().Length
                        );

                    var single =
                        items.FilterBy(
                            other.FilterBy(value).OrderBy(value)
                        );

                    var nested =
                        items
                            .FilterBy(
                                other.FilterBy(value).OrderBy(value)
                            )
                            .OrderBy(value);

                    var authored =
                        items.FilterBy(
                            other.FilterBy(value)
                                .OrderBy(value)
                        );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(InvocationExpressionSyntax),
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
                void M(int[] values)
                {
                    M(new ↓int
                        [3]↑);
                }
            }
            """,
            """
            class C
            {
                void M(int[] values)
                {
                    M(new int[3]);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(InvocationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            ExplicitUniqueAttribute = "nested entry break joins"
        )
    ]
    public Task Fix_nested_lists_stay_compact_when_the_only_break_joins_inside_a_nested_argument() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[] N(int[] values) => values;

                void M(int[] values)
                {
                    M(N(new ↓int
                        [3]↑));
                }
            }
            """,
            """
            class C
            {
                int[] N(int[] values) => values;

                void M(int[] values)
                {
                    M(N(new int[3]));
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(InvocationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment,
            ExplicitUniqueAttribute = "entry break remains"
        )
    ]
    public Task Fix_list_chops_when_a_guarded_break_remains_inside_an_entry() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int[] values)
                {
                    M↓(new int // keep
                        [3])↑;
                }
            }
            """,
            """
            class C
            {
                void M(int[] values)
                {
                    M(
                        new int // keep
                            [3]
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(InvocationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_delimiters_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int x, int y)
                {
                    M↓(1,2)↑;
                }
            }
            """,
            """
            class C
            {
                void M(int x, int y)
                {
                    M(1, 2);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(InvocationExpressionSyntax),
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
                void M()
                {
                    M↓(	1  ,  2 )↑;
                    N↓(  )↑;
                }

                void M(int x, int y) { }

                void N() { }
            }
            """,
            """
            class C
            {
                void M()
                {
                    M(1, 2);
                    N();
                }

                void M(int x, int y) { }

                void N() { }
            }
            """
        );
}

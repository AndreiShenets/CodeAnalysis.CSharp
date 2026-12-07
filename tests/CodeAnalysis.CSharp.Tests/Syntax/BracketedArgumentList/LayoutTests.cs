using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BracketedArgumentList;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(BracketedArgumentListSyntax),
            typeof(ElementAccessExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task No_diagnostic_for_short_lists_with_comment_protected_gap() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int[,,] grid, int[] items)
                {
                    var first = items[0];
                    var spaced = grid[  /* row */ 0, 1, 2];
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(BracketedArgumentListSyntax),
            typeof(ElementAccessExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_authored_multiline_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int[,] grid)
                {
                    var cell =
                        grid[
                            0,
                            1
                        ];
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(BracketedArgumentListSyntax),
            typeof(ElementAccessExpressionSyntax),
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
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static int Index(int value) => value;

                void M(int[,] grid)
                {
                    var cell =
                        grid↓[

                            Index(
                                0
                            )

                            ,


                        1

                            ]↑;
                }
            }
            """,
            """
            class C
            {
                static int Index(int value) => value;

                void M(int[,] grid)
                {
                    var cell =
                        grid[
                            Index(
                                0
                            ),
                            1
                        ];
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(BracketedArgumentListSyntax),
            typeof(ElementAccessExpressionSyntax),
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
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int[,,] grid)
                {
                    var cell =
                        grid↓[/* opener */
                        // row
                        0 // row tail

                        , 1

                        /* separator */ , 2 /* trailing
                         unchanged */

                            // closer
                            ]↑;
                }
            }
            """,
            """
            class C
            {
                void M(int[,,] grid)
                {
                    var cell =
                        grid[/* opener */
                            // row
                            0 // row tail
                            ,
                            1
                            /* separator */
                            ,
                            2 /* trailing
                         unchanged */
                            // closer
                        ];
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(BracketedArgumentListSyntax),
            typeof(ElementAccessExpressionSyntax),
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
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """"
            class C
            {
                void M(System.Collections.Generic.Dictionary<string, int> map)
                {
                    var value =
                        map↓["""
                          first

                          last
                          """]↑;
                }
            }
            """",
            """"
            class C
            {
                void M(System.Collections.Generic.Dictionary<string, int> map)
                {
                    var value =
                        map[
                            """
                            first

                            last
                            """
                        ];
                }
            }
            """"
        );

    [Test]
    [
        TestArea(
            typeof(BracketedArgumentListSyntax),
            typeof(ElementAccessExpressionSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_brackets_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int[,] grid)
                {
                    var item = grid↓[0,1]↑;
                }
            }
            """,
            """
            class C
            {
                void M(int[,] grid)
                {
                    var item = grid[0, 1];
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(BracketedArgumentListSyntax),
            typeof(ElementAccessExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_brackets_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int[,] grid)
                {
                    var item = grid↓[	0 ,  1 ]↑;
                }
            }
            """,
            """
            class C
            {
                void M(int[,] grid)
                {
                    var item = grid[0, 1];
                }
            }
            """
        );
}

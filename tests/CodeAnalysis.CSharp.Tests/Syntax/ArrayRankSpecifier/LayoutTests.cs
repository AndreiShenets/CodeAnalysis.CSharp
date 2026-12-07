using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArrayRankSpecifier;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ArrayRankSpecifierSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_compact_omitted_guarded_and_canonical_ranks() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int[] empty;

                int[,] omitted;

                int[, // keep
                    ,] guardedComma;

                int[ // keep
                ] guardedCloser;

                int[,] compactSized = new int[2, 3];

                int[][] jagged = new int[2][];

                int[,] canonicalSized =
                    new int[
                        2,
                        3
                    ];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayRankSpecifierSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_omitted_size_boundaries_join_without_separator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int↓[
                    ,
                ]↑ first;

                int↓[

                ]↑ second;
            }
            """,
            """
            class C
            {
                int[,] first;

                int[] second;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayRankSpecifierSyntax),
            typeof(FieldDeclarationSyntax),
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
    public Task Fix_guarded_omitted_size_boundaries_stay_independently_at_rank_levels() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int↓[, // keep

                ,
                    ]↑ first;

                int↓[ // keep
                        ]↑ second;

                int↓[,
                        // before closer
                            ]↑ third;
            }
            """,
            """
            class C
            {
                int[, // keep
                    ,] first;

                int[ // keep
                ] second;

                int[,
                    // before closer
                ] third;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayRankSpecifierSyntax),
            typeof(ArrayCreationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_authored_multiline_sized_rank_chops_one_size_per_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[,] first =
                    new int↓[2,
                        3]↑;

                int[,] second =
                    new int↓[

                        2
                        , 3
                    ]↑;

                int[] third =
                    new int↓[
            3]↑;
            }
            """,
            """
            class C
            {
                int[,] first =
                    new int[
                        2,
                        3
                    ];

                int[,] second =
                    new int[
                        2,
                        3
                    ];

                int[] third =
                    new int[
                        3
                    ];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayRankSpecifierSyntax),
            typeof(ArrayCreationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_multiline_size_chops_rank_and_aligns_raw_string_with_moved_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """"
            class C
            {
                int[] values =
                    new int↓["""
                      first
                      """.Length]↑;
            }
            """",
            """"
            class C
            {
                int[] values =
                    new int[
                        """
                        first
                        """.Length
                    ];
            }
            """"
        );

    [Test]
    [
        TestArea(
            typeof(ArrayRankSpecifierSyntax),
            typeof(ArrayTypeSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_rank_delimiters_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[,] values = new int↓[2,3]↑;
            }
            """,
            """
            class C
            {
                int[,] values = new int[2, 3];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayRankSpecifierSyntax),
            typeof(ArrayTypeSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_rank_delimiters_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int↓[	 ]↑ vector;
                int↓[ ,  , ]↑ cube;
                int[,] values = new int↓[ 2 ,  3 ]↑;
            }
            """,
            """
            class C
            {
                int[] vector;
                int[,,] cube;
                int[,] values = new int[2, 3];
            }
            """
        );
}

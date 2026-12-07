using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CollectionExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(CollectionExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_empty_below_equals_and_canonical_multiline_collections() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Collections.Generic;

            class C
            {
                static int[] items = [1];

                int[] compact = [1, 2];
                int[] empty = [];
                List<int> spread = [.. items, 3];

                int[] belowEquals =
                    [1, 2];

                int[] chopped =
                    [
                        1,
                        2,
                    ];

                int[] multilineEmpty =
                    [
                    ];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CollectionExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_multiline_collection_chops_joins_commas_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[] values =
                    ↓[1, 2
                    , 3

                    ]↑;
            }
            """,
            """
            class C
            {
                int[] values =
                    [
                        1,
                        2,
                        3
                    ];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CollectionExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_trailing_comma_is_kept_and_closer_comment_uses_entry_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[] values =
                    ↓[
                        1,
                    // last
                    ]↑;
            }
            """,
            """
            class C
            {
                int[] values =
                    [
                        1,
                        // last
                    ];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CollectionExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_multiline_literal_entry_chops_collection_without_shifting_literal_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string[] values =
                    ↓[@"first
            second", "third"]↑;
            }
            """,
            """
            class C
            {
                string[] values =
                    [
                        @"first
            second",
                        "third"
                    ];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CollectionExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            ExplicitUniqueAttribute = "entry break joins"
        )
    ]
    public Task Fix_collection_stays_compact_when_its_only_break_joins_inside_an_element() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[][] values =
                    [new ↓int
                        [3]↑];
            }
            """,
            """
            class C
            {
                int[][] values =
                    [new int[3]];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CollectionExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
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
                int[] A = ↓[1,2]↑;
            }
            """,
            """
            class C
            {
                int[] A = [1, 2];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CollectionExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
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
                int[] A = ↓[ 	1  ,  2  ,  ]↑;
                int[] B = ↓[  ]↑;
            }
            """,
            """
            class C
            {
                int[] A = [1, 2,];
                int[] B = [];
            }
            """
        );
}

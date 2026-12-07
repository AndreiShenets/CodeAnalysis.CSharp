using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TupleExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(TupleExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_named_nested_and_canonical_multiline_tuples() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                (int, int) compact = (1, 2);
                (int, int) spaced = (1, 2);
                (int first, int second) named = (first: 1, second: 2);
                ((int, int), int) nested = ((1, 2), 3);

                (int, int) belowEquals =
                    (1, 2);

                (int first, int second) chopped =
                    (
                        first: 1,
                        second: 2
                    );
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleExpressionSyntax),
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
    public Task Fix_multiline_tuple_chops_named_elements_joins_commas_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                (int first, int second, int third) values =
                    ↓(first: 1,

                        second: 2
                    , third: 3

                    )↑;
            }
            """,
            """
            class C
            {
                (int first, int second, int third) values =
                    (
                        first: 1,
                        second: 2,
                        third: 3
                    );
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment
        )
    ]
    public Task Fix_owned_comment_boundaries_keep_opener_comment_guarded_comma_and_closer_comment_at_entry_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                (int, int) values =
                    ↓(/* opener */
                1 // first
                    , 2
                // last
                    )↑;
            }
            """,
            """
            class C
            {
                (int, int) values =
                    (/* opener */
                        1 // first
                        ,
                        2
                        // last
                    );
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_predicted_multiline_element_chops_tuple_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                (System.Func<int, int>, int) values =
                    ↓(x => { return x; }, 1)↑;
            }
            """,
            """
            class C
            {
                (System.Func<int, int>, int) values =
                    (
                        x =>
                        {
                            return x;
                        },
                        1
                    );
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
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
                (int, int) value = ↓(1,2)↑;
            }
            """,
            """
            class C
            {
                (int, int) value = (1, 2);
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleExpressionSyntax),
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
                (int, int) value = ↓( 1 ,  2	)↑;
            }
            """,
            """
            class C
            {
                (int, int) value = (1, 2);
            }
            """
        );
}

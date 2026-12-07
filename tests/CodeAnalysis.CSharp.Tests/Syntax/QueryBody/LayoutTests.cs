using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.QueryBody;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(QueryBodySyntax),
            typeof(QueryExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_every_clause_kind_aligned_with_from() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var groups =
                        from item in items
                        from other in items
                        let doubled = item * 2
                        join match in items
                            on item equals match
                        join pair in items
                            on item equals pair
                        into pairs
                        where item > 0
                        orderby item descending, doubled
                        group doubled by item
                        into g
                        select g;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QueryBodySyntax),
            typeof(QueryExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_line_leading_body_chops_its_clauses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var positive =
                        from item in items
                        ↓where item > 0 orderby item select item↑;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var positive =
                        from item in items
                        where item > 0
                        orderby item
                        select item;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QueryBodySyntax),
            typeof(QueryExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_clause_starts_use_clause_baseline_and_remove_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var positive =
                        from item in items
                        ↓where item > 0
                            let doubled = item * 2

                    orderby doubled

                                select doubled↑;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var positive =
                        from item in items
                        where item > 0
                        let doubled = item * 2
                        orderby doubled
                        select doubled;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QueryBodySyntax),
            typeof(QueryExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_comments_between_clauses_use_clause_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var positive =
                        from item in items
                        ↓where item > 0 // positive
                                // ordered
                            orderby item
                        select item↑;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var positive =
                        from item in items
                        where item > 0 // positive
                        // ordered
                        orderby item
                        select item;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QueryBodySyntax),
            typeof(QueryExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_inline_continuation_starts_its_own_line_at_clause_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var groups =
                        from item in items
                        ↓group item by item into g
                        select g↑;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var groups =
                        from item in items
                        group item by item
                        into g
                        select g;
                }
            }
            """
        );
}

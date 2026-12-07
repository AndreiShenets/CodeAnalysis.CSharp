using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.QueryExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(QueryExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_short_select_and_group_queries() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var all = from item in items select item;
                    var grouped = from item in items group item by item % 2;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QueryExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_short_query_with_more_than_two_clauses_chops() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var positive =
                        ↓from item in items where item > 0 select item↑;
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
                        select item;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QueryExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_chopped_query_with_clauses_aligned_with_from() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var positive =
                        from item in items
                        where item > 0
                        select item;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QueryExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_authored_break_between_clauses_chops_whole_query() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var positive =
                        ↓from item in items where item > 0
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
                        where item > 0
                        select item;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QueryExpressionSyntax),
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
    public Task Fix_separated_body_start_uses_clause_baseline_and_removes_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var positive =
                        ↓from item in items

                                where item > 0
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
                        where item > 0
                        select item;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QueryExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_comments_before_body_start_use_clause_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var positive =
                        ↓from item in items // all items
                            // positive only
                            where item > 0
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
                        from item in items // all items
                        // positive only
                        where item > 0
                        select item;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QueryExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_multiline_select_clause_chops_query_without_shifting_its_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var pairs =
                        ↓from item in items select
                            new
                            {
                                Value = item
                            }↑;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var pairs =
                        from item in items
                        select
                            new
                            {
                                Value = item
                            };
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QueryExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_short_single_line_query_with_continuation_chops() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var groups =
                        ↓from item in items group item by item into g select g↑;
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

    [Test]
    [
        TestArea(
            typeof(QueryExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_between_from_clause_and_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(System.Func<int[]> GetItems)
                {
                    var result = ↓from item in GetItems() 	select item↑;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(System.Func<int[]> GetItems)
                {
                    var result = from item in GetItems() select item;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QueryExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_missing_whitespace_between_from_clause_and_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(System.Func<int[]> GetItems)
                {
                    var result = ↓from item in GetItems()select item↑;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(System.Func<int[]> GetItems)
                {
                    var result = from item in GetItems() select item;
                }
            }
            """
        );
}

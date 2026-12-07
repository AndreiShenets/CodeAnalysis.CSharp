using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.WhereClause;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(WhereClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_and_authored_separated_conditions() =>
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
                        where
                            item < 10
                        select item;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WhereClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_separated_condition_uses_clause_baseline_plus_one_and_removes_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var positive =
                        from item in items
                        ↓where

                                item > 0↑
                        select item;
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
                        where
                            item > 0
                        select item;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WhereClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_multiline_condition_moves_below_where() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(string[] texts)
                {
                    var matches =
                        from text in texts
                        ↓where text
                            is @"first
            second"↑
                        select text;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(string[] texts)
                {
                    var matches =
                        from text in texts
                        where
                            text
                                is @"first
            second"
                        select text;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WhereClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_missing_whitespace_before_parenthesized_condition() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var positive =
                        from item in items
                        ↓where(item > 0)↑
                        select item;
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
                        where (item > 0)
                        select item;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WhereClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_before_condition() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var positive =
                        from item in items
                        ↓where	 (item > 0)↑
                        select item;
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
                        where (item > 0)
                        select item;
                }
            }
            """
        );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SelectClause;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(SelectClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_separated_and_multiline_object_selections() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var inline =
                        from item in items
                        select item * 2;

                    var separated =
                        from item in items
                        select
                            item * 2;

                    var objects =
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
            typeof(SelectClauseSyntax),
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
    public Task Fix_separated_selection_uses_clause_baseline_plus_one_and_removes_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var doubled =
                        from item in items
                        ↓select

                        item * 2↑;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var doubled =
                        from item in items
                        select
                            item * 2;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SelectClauseSyntax),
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
    public Task Fix_multiline_selection_moves_below_select() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var texts =
                        from item in items
                        ↓select @"first
            second"↑;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var texts =
                        from item in items
                        select
                            @"first
            second";
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SelectClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_between_keyword_and_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var result = from item in items ↓select 	(item)↑;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var result = from item in items select (item);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SelectClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_missing_whitespace_between_keyword_and_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var result = from item in items ↓select(item)↑;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var result = from item in items select (item);
                }
            }
            """
        );
}

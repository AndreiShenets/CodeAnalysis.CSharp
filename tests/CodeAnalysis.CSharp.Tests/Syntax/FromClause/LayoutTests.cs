using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FromClause;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(FromClauseSyntax),
            typeof(QueryExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_typed_and_authored_separated_in_parts() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var inline =
                        from item in items
                        from int other in items
                        select item + other;

                    var separated =
                        from item
                            in items
                        from other
                            in items
                        select item + other;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(FromClauseSyntax),
            typeof(QueryExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_separated_in_part_uses_clause_baseline_plus_one_and_removes_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var all =
                        ↓from item

                                in items↑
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
                    var all =
                        from item
                            in items
                        select item;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(FromClauseSyntax),
            typeof(QueryExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_multiline_source_moves_in_part_and_source_below_in() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M()
                {
                    var characters =
                        ↓from character in @"first
            second"↑
                        select character;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M()
                {
                    var characters =
                        from character
                            in
                                @"first
            second"
                        select character;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(FromClauseSyntax),
            typeof(QueryExpressionSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_at_range_variable_and_source() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] values)
                {
                    var query =
                        ↓from int value in(values)↑
                        select value;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] values)
                {
                    var query =
                        from int value in (values)
                        select value;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(FromClauseSyntax),
            typeof(QueryExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_at_range_variable_and_source() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] values)
                {
                    var query =
                        ↓from  	 int  value  in  (values)↑
                        select value;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] values)
                {
                    var query =
                        from int value in (values)
                        select value;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(FromClauseSyntax),
            typeof(QueryExpressionSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_operand_break_keeps_clause_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                int[] items = [1];

                void M()
                {
                    var q = from x in ↓items.
                        AsEnumerable↑() select x;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                int[] items = [1];

                void M()
                {
                    var q = from x in items.AsEnumerable() select x;
                }
            }
            """
        );
}

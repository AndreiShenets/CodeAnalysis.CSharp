using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.QueryContinuation;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(QueryContinuationSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_chained_continuations_and_authored_identifier_break() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var counts =
                        from item in items
                        select item * 2
                        into doubled
                        group doubled by doubled
                        into
                            g
                        select g.Count();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QueryContinuationSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_continuation_body_starts_its_own_line_at_clause_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var groups =
                        from item in items
                        group item by item
                        ↓into g select g.Count()↑;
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
                        select g.Count();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QueryContinuationSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_separated_continuation_body_uses_clause_baseline_and_removes_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var groups =
                        from item in items
                        group item by item
                        ↓into g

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

    [Test]
    [
        TestArea(
            typeof(QueryContinuationSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_between_into_and_identifier() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var result =
                        from item in items
                        select item
                        ↓into 	grouped
                        select grouped↑;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var result =
                        from item in items
                        select item
                        into grouped
                        select grouped;
                }
            }
            """
        );
}

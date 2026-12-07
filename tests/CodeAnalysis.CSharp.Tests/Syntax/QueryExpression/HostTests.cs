using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.QueryExpression;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(QueryExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_equals_value_moves_chopped_query_below_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var values ↓= from item in items where item > 0 select item * 100↑;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var values =
                        from item in items
                        where item > 0
                        select item * 100;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QueryExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_return_keeps_from_inline_and_clauses_use_statement_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            class C
            {
                IEnumerable<int> M(int[] items)
                {
                    return ↓from item in items where item > 0 select item * 100↑;
                }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Linq;

            class C
            {
                IEnumerable<int> M(int[] items)
                {
                    return from item in items
                        where item > 0
                        select item * 100;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QueryExpressionSyntax),
            typeof(ArgumentSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_argument_chopped_query_chops_argument_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Collections.Generic;
            using System.Linq;

            class C
            {
                static void Use(IEnumerable<int> values) { }

                void M(int[] items)
                {
                    Use↓(from item in items where item > 0 select item * 100)↑;
                }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Linq;

            class C
            {
                static void Use(IEnumerable<int> values) { }

                void M(int[] items)
                {
                    Use(
                        from item in items
                        where item > 0
                        select item * 100
                    );
                }
            }
            """
        );
}

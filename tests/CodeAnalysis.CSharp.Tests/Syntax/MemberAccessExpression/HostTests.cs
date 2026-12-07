using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.MemberAccessExpression;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(MemberAccessExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_equals_value_moves_expanding_chain_below_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;

                void M(C items, int value, int values)
                {
                    var sorted ↓= items.FilterBy(value).OrderBy(value).ThenBy(values)↑;
                }
            }
            """,
            """
            class C
            {
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;

                void M(C items, int value, int values)
                {
                    var sorted =
                        items.FilterBy(value)
                            .OrderBy(value)
                            .ThenBy(values);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(MemberAccessExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_return_keeps_chain_start_inline_and_hops_use_statement_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;

                C M(C items, int value, int values)
                {
                    return ↓items.FilterBy(value).OrderBy(value).ThenBy↑(values);
                }
            }
            """,
            """
            class C
            {
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;

                C M(C items, int value, int values)
                {
                    return items.FilterBy(value)
                        .OrderBy(value)
                        .ThenBy(values);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(MemberAccessExpressionSyntax),
            typeof(ForEachStatementSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_foreach_expands_header_when_source_chain_expands() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] pairs)
                {
                    ↓foreach (var pair in pairs.Skip(1).Take(2).Reverse())
                        continue;↑
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] pairs)
                {
                    foreach (
                        var pair
                        in pairs.Skip(1)
                            .Take(2)
                            .Reverse()
                    )
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(MemberAccessExpressionSyntax),
            typeof(ArgumentSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_argument_chain_expansion_chops_containing_argument_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;
                static void Use(C value) { }

                void M(C items, int value, int values)
                {
                    Use↓(items.FilterBy(value).OrderBy(value).ThenBy(values))↑;
                }
            }
            """,
            """
            class C
            {
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;
                static void Use(C value) { }

                void M(C items, int value, int values)
                {
                    Use(
                        items.FilterBy(value)
                            .OrderBy(value)
                            .ThenBy(values)
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(MemberAccessExpressionSyntax),
            typeof(ArrowExpressionClauseSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_arrow_clause_moves_expanding_chain_below_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;

                C Sorted(C items, int value, int values) ↓=> items.FilterBy(value).OrderBy(value).ThenBy(values)↑;
            }
            """,
            """
            class C
            {
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;

                C Sorted(C items, int value, int values) =>
                    items.FilterBy(value)
                        .OrderBy(value)
                        .ThenBy(values);
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(MemberAccessExpressionSyntax),
            typeof(ArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_name_break_keeps_host_arguments_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string s = "";

                int Bar(int x) => x;

                void M()
                {
                    Bar(↓s.
                        Length↑);
                }
            }
            """,
            """
            class C
            {
                string s = "";

                int Bar(int x) => x;

                void M()
                {
                    Bar(s.Length);
                }
            }
            """
        );
}

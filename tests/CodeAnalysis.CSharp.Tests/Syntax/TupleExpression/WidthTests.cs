using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TupleExpression;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(TupleExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_many_short_entries_and_exactly_fifty_characters() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                (long, long, long) exactlyFifty =
                    (1000000000000000, 2000000000000000, 300000000000);

                (int, int, int, int, int, int) manyEntries =
                    (1, 2, 3, 4, 5, 6);
            }
            """
        );

    [Test]
    [TestArea(
        typeof(TupleExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Below,
        Items = ItemCount.Multiple
    )]
    public Task Fix_three_entries_at_fifty_one_characters_expand_below_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                (long, long, long) values =
                    ↓(1000000000000000, 2000000000000000, 3000000000000)↑;
            }
            """,
            """
            class C
            {
                (long, long, long) values =
                    (
                        1000000000000000,
                        2000000000000000,
                        3000000000000
                    );
            }
            """
        );

    [Test]
    [TestArea(
        typeof(TupleExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 20,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_overlong_compact_tuple_below_thresholds() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    object values =
                        (10, 20, 30);
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TupleExpressionSyntax),
        typeof(AssignmentExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_two_element_tuple_above_50_within_line_limit() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M((string, string) pair)
                {
                    (string firstLongVariableName, string secondLongVariableName) = pair;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(TupleExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        Items = ItemCount.Multiple
    )]
    public Task Fix_joinable_entry_break_in_overwidth_tuple_expands_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    var a ↓= (-
                        1000000000, 2000000000, 1000000000, 2000000000, 1000)↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    var a =
                        (
                            -1000000000,
                            2000000000,
                            1000000000,
                            2000000000,
                            1000
                        );
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(TupleExpressionSyntax),
        typeof(ConditionalExpressionSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_two_element_tuple_expands_when_any_element_exceeds_50() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int GetLineLeadingToken(int token) => token;
                int GetFirstToken() => 0;
                bool IsLineLeading(int child) => child > 0;

                (int, uint) M(C context, C parent, int child, bool flag) =>
                    flag
                        ? ↓(context.GetLineLeadingToken(parent.GetFirstToken()), context.IsLineLeading(child) ? 1u : 0u)↑
                        : (0, 0u);
            }
            """,
            """
            class C
            {
                int GetLineLeadingToken(int token) => token;
                int GetFirstToken() => 0;
                bool IsLineLeading(int child) => child > 0;

                (int, uint) M(C context, C parent, int child, bool flag) =>
                    flag
                        ? (
                            context.GetLineLeadingToken(parent.GetFirstToken()),
                            context.IsLineLeading(child) ? 1u : 0u
                        )
                        : (0, 0u);
            }
            """
        );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ElementAccessExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ElementAccessExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_attached_and_non_hop_brackets() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                C this[int index] => this;
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;

                void M(C items, int value, int key)
                {
                    var attached = items[value];
                    var called = items.FilterBy(value)[value];
                    var twoHops = items[key].FilterBy(value).OrderBy(value);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ElementAccessExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_receiver_bracket_breaks_join_without_separator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C this[int index] => this;
                C FilterBy(int value) => this;

                void M(C items, int value)
                {
                    var attached =
                        ↓items
                            [value]↑;

                    var called =
                        ↓items.FilterBy(value)

                        [value]↑;
                }
            }
            """,
            """
            class C
            {
                C this[int index] => this;
                C FilterBy(int value) => this;

                void M(C items, int value)
                {
                    var attached =
                        items[value];

                    var called =
                        items.FilterBy(value)[value];
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ElementAccessExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_protected_opener_uses_one_level_below_receiver_last_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C this[int index] => this;

                void M(C items, int value)
                {
                    var guarded =
                        ↓items // keep
                        [value]↑;
                }
            }
            """,
            """
            class C
            {
                C this[int index] => this;

                void M(C items, int value)
                {
                    var guarded =
                        items // keep
                            [value];
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ElementAccessExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_at_receiver_and_bracket() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[] items = [];

                void M()
                {
                    var x = ↓items 	[0]↑;
                }
            }
            """,
            """
            class C
            {
                int[] items = [];

                void M()
                {
                    var x = items[0];
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ElementAccessExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_argument_break_keeps_element_access_host_single_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int F(int value) => value;

                void M(int[] arr)
                {
                    var v = arr[F(↓value
                        :↑ 1)];
                }
            }
            """,
            """
            class C
            {
                int F(int value) => value;

                void M(int[] arr)
                {
                    var v = arr[F(value: 1)];
                }
            }
            """
        );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ElementAccessExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ElementAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_attached_spaced_and_non_hop_brackets() =>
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
                    var spaced = items [value];
                    var called = items.FilterBy(value)[value];
                    var twoHops = items[key].FilterBy(value).OrderBy(value);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ElementAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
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
    [TestArea(
        typeof(ElementAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment
    )]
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
}

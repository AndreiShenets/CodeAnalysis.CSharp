using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConditionalAccessExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ConditionalAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_short_and_canonical_conditional_chains() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                C this[int index] => this;
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;

                void M(C items, int value)
                {
                    var member = items?.FilterBy(value);
                    var element = items?[value];

                    var canonical =
                        items
                            ?.FilterBy(value)
                            ?.OrderBy(value)
                            .ThenBy(value);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant
    )]
    public Task Fix_more_than_two_hops_expand_with_question_dot_leading_each_hop() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C? Next => this;
                string? DisplayName => "";

                void M(C items)
                {
                    var name =
                        items?↓.Next?.Next?.DisplayName↑;
                }
            }
            """,
            """
            class C
            {
                C? Next => this;
                string? DisplayName => "";

                void M(C items)
                {
                    var name =
                        items?.Next
                            ?.Next
                            ?.DisplayName;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_split_question_moves_to_hop_line_and_protected_binding_stays_at_question_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;

                void M(C items, int value)
                {
                    var split =
                        ↓items.FilterBy(value)?
                            .OrderBy(value)↑;

                    var guarded =
                        ↓items.FilterBy(value)
                            ? // keep
                                    .OrderBy(value)↑;
                }
            }
            """,
            """
            class C
            {
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;

                void M(C items, int value)
                {
                    var split =
                        items.FilterBy(value)
                            ?.OrderBy(value);

                    var guarded =
                        items.FilterBy(value)
                            ? // keep
                            .OrderBy(value);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_question_dot_segments_with_attached_blocks_are_complex_and_expand_chain() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C? Next => this;
                C this[int index] => this;
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                string GetDisplayName() => "";

                void M(C items, int value, int first, int second)
                {
                    var sorted =
                        ↓items?.FilterBy(value).OrderBy(value)↑;

                    var name =
                        ↓items[first]?.Next[second]?.Next[first].GetDisplayName()↑;
                }
            }
            """,
            """
            class C
            {
                C? Next => this;
                C this[int index] => this;
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                string GetDisplayName() => "";

                void M(C items, int value, int first, int second)
                {
                    var sorted =
                        items
                            ?.FilterBy(value)
                            .OrderBy(value);

                    var name =
                        items[first]
                            ?.Next[second]
                            ?.Next[first]
                            .GetDisplayName();
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_whitespace_only_breaks_around_question_bracket_join_without_separator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C this[int index] => this;

                void M(C items, int first)
                {
                    var receiverBreak =
                        ↓items
                            ?[first]↑;

                    var questionBreak =
                        ↓items?
                            [first]↑;
                }
            }
            """,
            """
            class C
            {
                C this[int index] => this;

                void M(C items, int first)
                {
                    var receiverBreak =
                        items?[first];

                    var questionBreak =
                        items?[first];
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_excess_whitespace_at_receiver_and_binding() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C this[int index] => this;

                void M(C c)
                {
                    var member = ↓c 	?  .ToString()↑;
                    var element = ↓c  ?  [0]↑;
                }
            }
            """,
            """
            class C
            {
                C this[int index] => this;

                void M(C c)
                {
                    var member = c?.ToString();
                    var element = c?[0];
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalAccessExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment,
        ExplicitUniqueAttribute = "Chained hops after a guarded question token"
    )]
    public Task Fix_member_chain_after_guarded_question_token_places_hops_at_binding_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class N
            {
                public N A() => this;

                public N B() => this;

                public N C() => this;
            }

            class C
            {
                N? M(N? items) =>
                    items
                        ? // keep
                        ↓.A().B().C↑();
            }
            """,
            """
            class N
            {
                public N A() => this;

                public N B() => this;

                public N C() => this;
            }

            class C
            {
                N? M(N? items) =>
                    items
                        ? // keep
                        .A()
                        .B()
                        .C();
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment,
        ExplicitUniqueAttribute = "Comment after the member binding dot"
    )]
    public Task Fix_guarded_member_binding_dot_keeps_name_at_dot_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class N
            {
                public int F() => 1;
            }

            class C
            {
                void M(N? items)
                {
                    var guarded =
                        ↓items?
                        . // keep
                        F()↑;
                }
            }
            """,
            """
            class N
            {
                public int F() => 1;
            }

            class C
            {
                void M(N? items)
                {
                    var guarded =
                        items
                            ?. // keep
                            F();
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalAccessExpressionSyntax),
        typeof(BinaryExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine,
        ExplicitUniqueAttribute = "Element binding after a guarded question token"
    )]
    public Task Fix_gap_after_guarded_question_token_before_element_binding_is_removed() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(int[]? items) =>
                    ↓items? // keep

                    [0] ?? 0↑;
            }
            """,
            """
            class C
            {
                int M(int[]? items) =>
                    items? // keep
                    [0]
                    ?? 0;
            }
            """
        );
}

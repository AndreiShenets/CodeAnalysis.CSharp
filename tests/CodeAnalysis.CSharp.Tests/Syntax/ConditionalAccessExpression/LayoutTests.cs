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
                C? NextElement => this;
                string? LongDisplayNameValue => "";

                void M(C items)
                {
                    var name =
                        items?↓.NextElement?.NextElement?.LongDisplayNameValue↑;
                }
            }
            """,
            """
            class C
            {
                C? NextElement => this;
                string? LongDisplayNameValue => "";

                void M(C items)
                {
                    var name =
                        items?.NextElement
                            ?.NextElement
                            ?.LongDisplayNameValue;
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
                C this[int index] => this;

                void M(C items, int value)
                {
                    var split =
                        ↓items.FilterBy(value)?
                            .OrderBy(value)↑;

                    var guarded =
                        ↓items.FilterBy(value)
                            ? // keep
                                    .OrderBy(value)↑;

                    var chained =
                        items.FilterBy(value)
                            ? // keep
                            ↓.OrderBy(value).OrderBy(value).OrderBy↑(value);

                    var guardedDot =
                        ↓items?
                        . // keep
                        OrderBy(value)↑;

                    var element =
                        ↓items.FilterBy(value)? // keep

                        [0]↑;
                }
            }
            """,
            """
            class C
            {
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                C this[int index] => this;

                void M(C items, int value)
                {
                    var split =
                        items.FilterBy(value)
                            ?.OrderBy(value);

                    var guarded =
                        items.FilterBy(value)
                            ? // keep
                            .OrderBy(value);

                    var chained =
                        items.FilterBy(value)
                            ? // keep
                            .OrderBy(value)
                            .OrderBy(value)
                            .OrderBy(value);

                    var guardedDot =
                        items
                            ?. // keep
                            OrderBy(value);

                    var element =
                        items.FilterBy(value)? // keep
                        [0];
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
    public Task Fix_question_dot_chains_follow_standard_expansion_thresholds() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C? Next => this;
                C this[int index] => this;
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;
                string GetDisplayName() => "";

                void M(C items, int value, int first, int second)
                {
                    var compact = items?.FilterBy(value).OrderBy(value);
                    var terminal = items.Next?.GetDisplayName();

                    var sorted =
                        items?↓.FilterBy(value).OrderBy(value).ThenBy↑(value);

                    var name =
                        items[first]?↓.Next[second]?.Next[first].GetDisplayName()↑;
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
                C ThenBy(int value) => this;
                string GetDisplayName() => "";

                void M(C items, int value, int first, int second)
                {
                    var compact = items?.FilterBy(value).OrderBy(value);
                    var terminal = items.Next?.GetDisplayName();

                    var sorted =
                        items?.FilterBy(value)
                            .OrderBy(value)
                            .ThenBy(value);

                    var name =
                        items[first]?.Next[second]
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
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_guarded_element_binding_in_complex_chain_continues_one_level_in() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C? Next => this;
                C this[int index] => this;
                string GetDisplayName() => "";

                void M(C items, int first, int second)
                {
                    var name =
                        ↓items[first]?.Next // c
                        [second]?.Next[first].GetDisplayName()↑;
                }
            }
            """,
            """
            class C
            {
                C? Next => this;
                C this[int index] => this;
                string GetDisplayName() => "";

                void M(C items, int first, int second)
                {
                    var name =
                        items[first]
                            ?.Next // c
                                [second]
                            ?.Next[first]
                            .GetDisplayName();
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalAccessExpressionSyntax),
        typeof(ArgumentListSyntax),
        AssertionKind.Fix,
        Trigger.JoinableBreak,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_joinable_operator_break_keeps_host_arguments_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[]? items;

                int? Bar(int? x) => x;

                void M()
                {
                    Bar(↓items
                        ?[0]↑);
                }
            }
            """,
            """
            class C
            {
                int[]? items;

                int? Bar(int? x) => x;

                void M()
                {
                    Bar(items?[0]);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberBindingExpressionSyntax),
        typeof(ArgumentListSyntax),
        AssertionKind.Fix,
        Trigger.JoinableBreak,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_joinable_member_binding_break_keeps_host_arguments_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string? s;

                int? Bar(int? x) => x;

                void M()
                {
                    Bar(s?↓.
                        Length↑);
                }
            }
            """,
            """
            class C
            {
                string? s;

                int? Bar(int? x) => x;

                void M()
                {
                    Bar(s?.Length);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalAccessExpressionSyntax),
        typeof(AssignmentExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_chain_after_conditional_element_access_continues_assignment_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    C A() => this;

                    C B() => this;

                    int D() => 1;

                    void M(C[]? items)
                    {
                        int? x;

                        x
                            = items?↓[0].A().B().D↑();
                    }
                }
                """,
                """
                class C
                {
                    C A() => this;

                    C B() => this;

                    int D() => 1;

                    void M(C[]? items)
                    {
                        int? x;

                        x
                            = items?[0].A()
                                .B()
                                .D();
                    }
                }
                """
            );

    // The split question after an #if line joins its binding; the directive stays in column zero.
    [Test]
    [TestArea(
        typeof(ConditionalAccessExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.JoinableBreak,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Directive | TriviaKind.DisabledText
    )]
    public Task Fix_split_question_after_directive_joins_binding_and_keeps_directive_in_column_zero() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object? M(string? s) =>
                    ↓s
            #if true
                        ?
                        .ToString()↑;
            #else
                        ;
            #endif
            }
            """,
            """
            class C
            {
                object? M(string? s) =>
                    s
            #if true
                        ?.ToString();
            #else
                        ;
            #endif
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConditionalAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_multiline_delimited_receiver_expands_one_hop_conditional_chain() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Threading.Tasks;

            class C
            {
                C GetCollection(string name) => this;
                Task<C?> FindAsync(int id) => Task.FromResult<C?>(this);
                Task<C> SingleAsync() => Task.FromResult(this);

                async Task M(C database, int id)
                {
                    C? file =
                        await ↓(
                            await database.GetCollection("thread-files")
                                .FindAsync(id)
                        )?.SingleAsync()↑!;

                    C? forgiving =
                        await ↓(
                            await database.GetCollection("thread-files")
                                .FindAsync(id)
                        )!?.SingleAsync()↑!;
                }
            }
            """,
            """
            using System.Threading.Tasks;

            class C
            {
                C GetCollection(string name) => this;
                Task<C?> FindAsync(int id) => Task.FromResult<C?>(this);
                Task<C> SingleAsync() => Task.FromResult(this);

                async Task M(C database, int id)
                {
                    C? file =
                        await (
                            await database.GetCollection("thread-files")
                                .FindAsync(id)
                        )
                        ?.SingleAsync()!;

                    C? forgiving =
                        await (
                            await database.GetCollection("thread-files")
                                .FindAsync(id)
                        )!
                        ?.SingleAsync()!;
                }
            }
            """
        );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.MemberAccessExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_short_two_hop_and_independently_counted_chains() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                C this[int index] => this;
                C Settings => this;
                C Filter(C other) => this;
                C FilterBy(int value) => this;
                C FilterBy(int first, int second) => this;
                C FilterBy(string text) => this;
                C FilterBy(C other) => this;
                C Create<T>(int value) => this;
                C Order(int value) => this;
                C OrderBy(int value) => this;
                C OrderBy(int first, int second) => this;
                C ThenBy(int value) => this;

                void M(C items, C other, int value, int key)
                {
                    var nested = items.Filter(other.Settings.Order(key)).Order(key);
                    var text = items.FilterBy("a.b.c.d").OrderBy(value) /* .x.y.z */;
                    var spaced = items.FilterBy(value).OrderBy(value);
                    var named = items.FilterBy(nameof(value)).OrderBy(value);
                    var call = items.FilterBy(other.OrderBy(key)).OrderBy(key);
                    var element = items.FilterBy(other[key]).OrderBy(key);
                    var staticPath = System.Linq.Enumerable.Empty<int>().ToString();
                    var genericOneHop = Create<int>(value).Order(key);
                    var genericTwoHops = Create<int>(value).Order(key).ThenBy(key);
                    var genericConditional = Create<int>(value)?.Order(key);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_canonical_chains_with_inline_or_separated_first_hop() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                C FilterBy(int value) => this;
                C FilterBy(int first, int second) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;

                void M(C items, int value, int first, int second)
                {
                    var inlineFirst =
                        items.FilterBy(value)
                            .OrderBy(value)
                            .ThenBy(value);

                    var separatedFirst =
                        items
                            .FilterBy(value)
                            .OrderBy(value);

                    var multilineFirst =
                        items
                            .FilterBy(
                                first,
                                second
                            )
                            .OrderBy(value);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_more_than_two_counted_hops_expand_and_static_path_hops_are_not_counted() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                C Next => this;
                C Settings => this;
                C Display => this;
                C FilterBy(int value) => this;
                C FilterBy(int first, int second) => this;
                C OrderBy(int value) => this;
                C OrderBy(int first, int second) => this;
                C ThenBy(int value) => this;
                static bool IsPositive(int value) => value > 0;

                void M(C items, int value, int values, int first, int second)
                {
                    var twoHops =
                        items.FilterBy(value, first).OrderBy(value, first);

                    var threeHops =
                        ↓items.FilterBy(value).OrderBy(value).ThenBy↑(value);

                    var shortProperties =
                        items.Next.Next.Next;

                    var longProperties =
                        ↓items.Settings.Display.Settings.Display.Settings.Next↑;

                    var sorted =
                        ↓items.Settings.Display.FilterBy(value).OrderBy↑(value);

                    var range =
                        ↓System.Linq.Enumerable.Range(first, second).Where(IsPositive).ToList↑();

                    var shortForgiving =
                        items!.Next!.Next!.FilterBy(value);

                    var forgiving =
                        ↓items!.Next!.Next!.FilterBy(value).OrderBy↑(value);
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                C Next => this;
                C Settings => this;
                C Display => this;
                C FilterBy(int value) => this;
                C FilterBy(int first, int second) => this;
                C OrderBy(int value) => this;
                C OrderBy(int first, int second) => this;
                C ThenBy(int value) => this;
                static bool IsPositive(int value) => value > 0;

                void M(C items, int value, int values, int first, int second)
                {
                    var twoHops =
                        items.FilterBy(value, first).OrderBy(value, first);

                    var threeHops =
                        items.FilterBy(value)
                            .OrderBy(value)
                            .ThenBy(value);

                    var shortProperties =
                        items.Next.Next.Next;

                    var longProperties =
                        items.Settings
                            .Display
                            .Settings
                            .Display
                            .Settings
                            .Next;

                    var sorted =
                        items.Settings
                            .Display
                            .FilterBy(value)
                            .OrderBy(value);

                    var range =
                        System.Linq.Enumerable.Range(first, second)
                            .Where(IsPositive)
                            .ToList();

                    var shortForgiving =
                        items!.Next!.Next!.FilterBy(value);

                    var forgiving =
                        items!.Next
                            !.Next
                            !.FilterBy(value)
                            .OrderBy(value);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_complex_segment_expands_two_hop_chain_and_complex_head_moves_first_hop() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C this[int index] => this;
                C FilterBy(int value) => this;
                C FilterBy(C other) => this;
                C FilterByEverySelectedCategoryRegionAndYear(int value) => this;
                C FilterByEverySelectedCategoryRegionAndYears(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;
                static C GetItems() => new();

                void M(C items, C other, int value, int values, int first, int second)
                {
                    var single = items.FilterBy(value)[first][second];

                    var exact =
                        ↓items.FilterByEverySelectedCategoryRegionAndYear(value).OrderBy(value).ThenBy↑(value);

                    var longer =
                        ↓items.FilterByEverySelectedCategoryRegionAndYears(value).OrderBy↑(value);

                    var final =
                        ↓items[first].FilterBy(value).OrderBy↑(value)[second];

                    var hop =
                        ↓items.FilterBy(value)[first][second].OrderBy↑(value)[first][second];

                    var receiver =
                        ↓GetItems()[first].FilterBy(value).OrderBy↑(value);

                    var nested =
                        ↓items.FilterBy(other.FilterBy(value).OrderBy(value)).OrderBy↑(values);
                }
            }
            """,
            """
            class C
            {
                C this[int index] => this;
                C FilterBy(int value) => this;
                C FilterBy(C other) => this;
                C FilterByEverySelectedCategoryRegionAndYear(int value) => this;
                C FilterByEverySelectedCategoryRegionAndYears(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;
                static C GetItems() => new();

                void M(C items, C other, int value, int values, int first, int second)
                {
                    var single = items.FilterBy(value)[first][second];

                    var exact =
                        items.FilterByEverySelectedCategoryRegionAndYear(value)
                            .OrderBy(value)
                            .ThenBy(value);

                    var longer =
                        items
                            .FilterByEverySelectedCategoryRegionAndYears(value)
                            .OrderBy(value);

                    var final =
                        items[first].FilterBy(value)
                            .OrderBy(value)[second];

                    var hop =
                        items
                            .FilterBy(value)[first][second]
                            .OrderBy(value)[first][second];

                    var receiver =
                        GetItems()[first]
                            .FilterBy(value)
                            .OrderBy(value);

                    var nested =
                        items
                            .FilterBy(
                                other.FilterBy(value).OrderBy(value)
                            )
                            .OrderBy(values);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_authored_hop_break_expands_whole_chain_preserving_first_hop_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;

                void M(C items, int value)
                {
                    var inlineFirst =
                        ↓items.FilterBy(value)
                            .OrderBy(value).ThenBy↑(value);

                    var separatedFirst =
                        ↓items
                        .FilterBy(value).OrderBy↑(value);
                }
            }
            """,
            """
            class C
            {
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;

                void M(C items, int value)
                {
                    var inlineFirst =
                        items.FilterBy(value)
                            .OrderBy(value)
                            .ThenBy(value);

                    var separatedFirst =
                        items
                            .FilterBy(value)
                            .OrderBy(value);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant
    )]
    public Task Fix_multiline_earlier_hop_expands_chain_and_moves_first_hop() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C FilterBy(int first, int second) => this;
                C OrderBy(int value) => this;

                void M(C items, int first, int second)
                {
                    var value =
                        ↓items.FilterBy(
                            first,
                            second
                        ).OrderBy↑(first);
                }
            }
            """,
            """
            class C
            {
                C FilterBy(int first, int second) => this;
                C OrderBy(int value) => this;

                void M(C items, int first, int second)
                {
                    var value =
                        items
                            .FilterBy(
                                first,
                                second
                            )
                            .OrderBy(first);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(ExpressionStatementSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_multiline_final_hop_list_expands_call_chain_keeping_short_first_hop() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C Settings => this;
                C FilterBy(int value) => this;
                C OrderBy(int first, int second) => this;

                void M(C items, int value, int first, int second)
                {
                    ↓items.FilterBy(value).OrderBy↑(
                        first,
                        second
                    );

                    ↓items.FilterBy(value).Settings.OrderBy↑(
                        first,
                        second
                    );
                }
            }
            """,
            """
            class C
            {
                C Settings => this;
                C FilterBy(int value) => this;
                C OrderBy(int first, int second) => this;

                void M(C items, int value, int first, int second)
                {
                    items.FilterBy(value)
                        .OrderBy(
                            first,
                            second
                        );

                    items.FilterBy(value)
                        .Settings
                        .OrderBy(
                            first,
                            second
                        );
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(ExpressionStatementSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_static_paths_and_single_hop_calls_with_multiline_final_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                C FilterBy(int value) => this;
                static C GetItems() => new();

                void M(C service, int value, bool condition)
                {
                    System.Diagnostics.Debug.Assert(condition, "The repository must contain active customers");

                    System.Console.WriteLine(
                        value
                    );

                    service.FilterBy(
                        value
                    );

                    GetItems().FilterBy(
                        value
                    );
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_misindented_hops_use_flat_chain_baseline_and_lose_structural_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;

                void M(C items, int value)
                {
                    var sorted =
                        ↓items.FilterBy(value)

                                .OrderBy(value)
                                    .ThenBy↑(value);
                }
            }
            """,
            """
            class C
            {
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;

                void M(C items, int value)
                {
                    var sorted =
                        items.FilterBy(value)
                            .OrderBy(value)
                            .ThenBy(value);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_whitespace_only_hop_internal_breaks_join_and_protected_name_stays_at_dot_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C Next => this;
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;

                void M(C items, int value)
                {
                    var joined =
                        ↓items.FilterBy(value)
                            .
                            OrderBy↑(value);

                    var guarded =
                        ↓items.FilterBy(value)
                            . // keep
                                    OrderBy↑(value);

                    var split =
                        ↓items!
                            .Next!
                            .FilterBy↑(value);
                }
            }
            """,
            """
            class C
            {
                C Next => this;
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;

                void M(C items, int value)
                {
                    var joined =
                        items.FilterBy(value)
                            .OrderBy(value);

                    var guarded =
                        items.FilterBy(value)
                            . // keep
                            OrderBy(value);

                    var split =
                        items
                            !.Next
                            !.FilterBy(value);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment | TriviaKind.BlockComment
    )]
    public Task Fix_comments_between_hops_keep_ownership_and_standalone_comment_accompanies_next_hop() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;

                void M(C items, int value)
                {
                    var sorted =
                        ↓items.FilterBy(value) /* first */
                                // before order
                        .OrderBy↑(value);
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
                    var sorted =
                        items.FilterBy(value) /* first */
                            // before order
                            .OrderBy(value);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_pointer_member_access_hops_lead_with_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe struct Node
                {
                    public Node* Next;
                    public int Value;

                    public Node* Find(int key) => Next;

                    static int Read(Node* first, int value)
                    {
                        var result =
                            ↓first->Find(value)->Find(value)->Find(value)->Value↑;

                        return result;
                    }
                }
                """,
                """
                unsafe struct Node
                {
                    public Node* Next;
                    public int Value;

                    public Node* Find(int key) => Next;

                    static int Read(Node* first, int value)
                    {
                        var result =
                            first->Find(value)
                                ->Find(value)
                                ->Find(value)
                                ->Value;

                        return result;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_excess_whitespace_around_dot_and_pointer_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            unsafe struct C
            {
                int value;

                int M(C other) => ↓other  .	value↑;
                int N(C* other) => ↓other  ->	value↑;
            }
            """,
            """
            unsafe struct C
            {
                int value;

                int M(C other) => other.value;
                int N(C* other) => other->value;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(ExpressionStatementSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant
    )]
    public Task Fix_multiline_receiver_call_expands_chain_and_moves_first_hop() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    ↓Foo(
                        x =>
                        {
                            return x;
                        }
                    ).Bar↑(1, 2);
                }

                C Foo(System.Func<int, int> f) => this;

                void Bar(int a, int b) { }
            }
            """,
            """
            class C
            {
                void M()
                {
                    Foo(
                        x =>
                        {
                            return x;
                        }
                    )
                    .Bar(1, 2);
                }

                C Foo(System.Func<int, int> f) => this;

                void Bar(int a, int b) { }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_multiline_receiver_call_to_method_named_nameof_expands_chain() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    static C nameof(int x, int y) => new C();

                    int M() =>
                        ↓nameof(
                            1,
                            2
                        ).N↑();

                    int N() => 0;
                }
                """,
                """
                class C
                {
                    static C nameof(int x, int y) => new C();

                    int M() =>
                        nameof(
                            1,
                            2
                        )
                        .N();

                    int N() => 0;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.JoinableBreak,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_joinable_generic_name_break_keeps_two_hop_chain_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    C Get<T>() => this;

                    void M(C items)
                    {
                        var r = items.↓Get
                            <int>↑().Get<int>();
                    }
                }
                """,
                """
                class C
                {
                    C Get<T>() => this;

                    void M(C items)
                    {
                        var r = items.Get<int>().Get<int>();
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_multiline_nameof_receiver_expands_one_hop_chain() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    C @nameof(int n) => this;

                    C N() => this;

                    C First() =>
                        ↓@nameof(
                            1
                        ).N↑();

                    C Second() =>
                        ↓nameof(
                            1
                        ).N↑();
                }

                class D
                {
                    int Third(int value) =>
                        ↓nameof(
                            value
                        ).Length↑;
                }
                """,
                """
                class C
                {
                    C @nameof(int n) => this;

                    C N() => this;

                    C First() =>
                        @nameof(
                            1
                        )
                        .N();

                    C Second() =>
                        nameof(
                            1
                        )
                        .N();
                }

                class D
                {
                    int Third(int value) =>
                        nameof(
                            value
                        )
                        .Length;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_multiline_delegate_invocation_after_index_expands_one_hop_chain() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                using System;

                class C
                {
                    C N() => this;

                    C M(Func<C>[] fs) =>
                        ↓fs[
                            0
                        ]().N↑();
                }
                """,
                """
                using System;

                class C
                {
                    C N() => this;

                    C M(Func<C>[] fs) =>
                        fs[
                            0
                        ]()
                        .N();
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(ElementAccessExpressionSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_head_call_and_computed_indexer_break_before_first_hop_while_simple_indexer_stays_attached() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;

            class C
            {
                int Count => 1;
                C this[int index] => this;
                C this[Index index] => this;
                C GetAttributes() => this;
                C GetLastToken() => this;
                C GetNextToken() => this;

                void M(C attributes)
                {
                    var simple =
                        ↓attributes[0].GetLastToken().GetNextToken().GetNextToken↑();

                    var fromEnd =
                        ↓attributes[^1].GetLastToken().GetNextToken().GetNextToken↑();

                    var computed =
                        ↓attributes[attributes.Count - 1].GetLastToken().GetNextToken↑();

                    var callHead =
                        ↓GetAttributes().GetLastToken().GetNextToken().GetNextToken↑();
                }
            }
            """,
            """
            using System;

            class C
            {
                int Count => 1;
                C this[int index] => this;
                C this[Index index] => this;
                C GetAttributes() => this;
                C GetLastToken() => this;
                C GetNextToken() => this;

                void M(C attributes)
                {
                    var simple =
                        attributes[0].GetLastToken()
                            .GetNextToken()
                            .GetNextToken();

                    var fromEnd =
                        attributes[^1].GetLastToken()
                            .GetNextToken()
                            .GetNextToken();

                    var computed =
                        attributes[attributes.Count - 1]
                            .GetLastToken()
                            .GetNextToken();

                    var callHead =
                        GetAttributes()
                            .GetLastToken()
                            .GetNextToken()
                            .GetNextToken();
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "MultilineDelimitedHeadAlignment"
    )]
    public Task Fix_leading_multiline_delimited_heads_align_broken_hops_with_closing_delimiter() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading.Tasks;

            class C
            {
                C Create(int a, int b) => this;
                C Next() => this;
                Task<C> CreateAsync() => Task.FromResult(this);

                async Task M(bool flag)
                {
                    var dict =
                        ↓new Dictionary<string, string>()
                        {
                            ["a"] = "b"
                        }
                            .ToArray↑();

                    var list =
                        ↓new[]
                        {
                            "a",
                            "b"
                        }
                            .ToList↑();

                    var call =
                        ↓Create(
                            1,
                            2
                        )
                            .Next↑();

                    var awaited =
                        await ↓(
                            flag
                                ? CreateAsync()
                                : CreateAsync()
                        )
                            .ConfigureAwait↑(false);
                }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading.Tasks;

            class C
            {
                C Create(int a, int b) => this;
                C Next() => this;
                Task<C> CreateAsync() => Task.FromResult(this);

                async Task M(bool flag)
                {
                    var dict =
                        new Dictionary<string, string>()
                        {
                            ["a"] = "b"
                        }
                        .ToArray();

                    var list =
                        new[]
                        {
                            "a",
                            "b"
                        }
                        .ToList();

                    var call =
                        Create(
                            1,
                            2
                        )
                        .Next();

                    var awaited =
                        await (
                            flag
                                ? CreateAsync()
                                : CreateAsync()
                        )
                        .ConfigureAwait(false);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(ExpressionStatementSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "SingleTerminalCallPropertyPath"
    )]
    public Task No_diagnostic_single_terminal_call_on_short_property_path_keeps_path_joined() =>
        StructuralHonestyAnalyzer.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    C TestState => this;
                    C AdditionalReferences => this;
                    C AdditionalFiles => this;
                    C SolutionTransforms => this;
                    void Add(object item) { }
                    static object Create(object first, object second) => first;

                    void M(C test, string fileName, string content)
                    {
                        test.TestState.AdditionalReferences.Add(
                            Create(
                                fileName,
                                content
                            )
                        );

                        test.SolutionTransforms.Add(
                            Create(
                                fileName,
                                content
                            )
                        );

                        test.TestState.AdditionalFiles.Add((fileName, content));
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_multiline_delimited_receiver_expands_one_hop_chain() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading.Tasks;

            class C
            {
                C this[int first, int second] => this;
                C Create<T>(int value) => this;
                C GetCollection(string name) => this;
                Task<C> FindAsync(int id) => Task.FromResult(this);
                Task<C> SingleAsync() => Task.FromResult(this);
                C Next() => this;

                async Task M(C database, C items, int id, int first, int second)
                {
                    C file =
                        await ↓(
                            await database.GetCollection("thread-files")
                                .FindAsync(id)
                        ).SingleAsync↑();

                    C forgiving =
                        await ↓(
                            await database.GetCollection("thread-files")
                                .FindAsync(id)
                        )!.SingleAsync↑();

                    var dict =
                        ↓new Dictionary<string, string>()
                        {
                            ["a"] = "b"
                        }.ToArray↑();

                    var list =
                        ↓new[]
                        {
                            "a",
                            "b"
                        }.ToList↑();

                    var indexed =
                        ↓items[
                            first,
                            second
                        ].Next↑();

                    var genericCall =
                        ↓Create<
                            int
                        >(first).Next↑();
                }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading.Tasks;

            class C
            {
                C this[int first, int second] => this;
                C Create<T>(int value) => this;
                C GetCollection(string name) => this;
                Task<C> FindAsync(int id) => Task.FromResult(this);
                Task<C> SingleAsync() => Task.FromResult(this);
                C Next() => this;

                async Task M(C database, C items, int id, int first, int second)
                {
                    C file =
                        await (
                            await database.GetCollection("thread-files")
                                .FindAsync(id)
                        )
                        .SingleAsync();

                    C forgiving =
                        await (
                            await database.GetCollection("thread-files")
                                .FindAsync(id)
                        )
                        !.SingleAsync();

                    var dict =
                        new Dictionary<string, string>()
                        {
                            ["a"] = "b"
                        }
                        .ToArray();

                    var list =
                        new[]
                        {
                            "a",
                            "b"
                        }
                        .ToList();

                    var indexed =
                        items[
                            first,
                            second
                        ]
                        .Next();

                    var genericCall =
                        Create<
                            int
                        >(first)
                        .Next();
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant
    )]
    public Task Fix_single_line_delimited_receiver_predicted_multiline_expands_one_hop_chain() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b, bool c, bool d)
                {
                    var predicted =
                        ↓(a || b || c || d).ToString↑();
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b, bool c, bool d)
                {
                    var predicted =
                        (
                            a
                            || b
                            || c
                            || d
                        )
                        .ToString();
                }
            }
            """
        );
}

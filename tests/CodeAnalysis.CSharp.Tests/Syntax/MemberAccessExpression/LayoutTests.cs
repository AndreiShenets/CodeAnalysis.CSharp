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
                C FilterBy(int value) => this;
                C FilterBy(int first, int second) => this;
                C FilterBy(string text) => this;
                C FilterBy(C other) => this;
                C OrderBy(int value) => this;
                C OrderBy(int first, int second) => this;
                C ThenBy(int value) => this;

                void M(C items, C other, int value, int key)
                {
                    var nested = items.FilterBy(other.Settings.OrderBy(key)).OrderBy(key);
                    var text = items.FilterBy("a.b.c.d").OrderBy(value) /* .x.y.z */;
                    var spaced = items .FilterBy(value) .OrderBy(value);
                    var named = items.FilterBy(nameof(value)).OrderBy(value);
                    var call = items.FilterBy(other.OrderBy(key)).OrderBy(key);
                    var element = items.FilterBy(other[key]).OrderBy(key);
                    var staticPath = System.Linq.Enumerable.Empty<int>().ToString();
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
    public Task Fix_more_than_two_hops_expand_while_short_two_hop_chains_stay_inline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C Next => this;
                C FilterBy(int value) => this;
                C FilterBy(int first, int second) => this;
                C OrderBy(int value) => this;
                C OrderBy(int first, int second) => this;
                C ThenBy(int value) => this;

                void M(C items, int value, int values)
                {
                    var twoHops =
                        items.FilterBy(value, values).OrderBy(value, values);

                    var threeHops =
                        ↓items.FilterBy(value).OrderBy(value).ThenBy↑(value);

                    var properties =
                        ↓items.Next.Next.Next↑;
                }
            }
            """,
            """
            class C
            {
                C Next => this;
                C FilterBy(int value) => this;
                C FilterBy(int first, int second) => this;
                C OrderBy(int value) => this;
                C OrderBy(int first, int second) => this;
                C ThenBy(int value) => this;

                void M(C items, int value, int values)
                {
                    var twoHops =
                        items.FilterBy(value, values).OrderBy(value, values);

                    var threeHops =
                        items.FilterBy(value)
                            .OrderBy(value)
                            .ThenBy(value);

                    var properties =
                        items.Next
                            .Next
                            .Next;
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
        Gaps = Gap.SingleBlankLine,
        ExplicitUniqueAttribute = "SegmentLength"
    )]
    public Task Fix_segment_over_fifty_characters_is_complex_and_moves_first_hop() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C FilterByEverySelectedCategoryRegionAndYear(int value) => this;
                C FilterByEverySelectedCategoryRegionAndYears(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;

                void M(C items, int value)
                {
                    var exact =
                        ↓items.FilterByEverySelectedCategoryRegionAndYear(value).OrderBy(value).ThenBy↑(value);

                    var longer =
                        ↓items.FilterByEverySelectedCategoryRegionAndYears(value).OrderBy↑(value);
                }
            }
            """,
            """
            class C
            {
                C FilterByEverySelectedCategoryRegionAndYear(int value) => this;
                C FilterByEverySelectedCategoryRegionAndYears(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;

                void M(C items, int value)
                {
                    var exact =
                        items.FilterByEverySelectedCategoryRegionAndYear(value)
                            .OrderBy(value)
                            .ThenBy(value);

                    var longer =
                        items
                            .FilterByEverySelectedCategoryRegionAndYears(value)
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
        Gaps = Gap.SingleBlankLine,
        ExplicitUniqueAttribute = "SegmentComplexity"
    )]
    public Task Fix_complex_segment_expands_two_hop_chain_and_complex_head_moves_first_hop() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C this[int index] => this;
                C FilterBy(int value) => this;
                C FilterBy(C other) => this;
                C OrderBy(int value) => this;
                static C GetItems() => new();

                void M(C items, C other, int value, int values, int first, int second)
                {
                    var single = items.FilterBy(value)[first][second];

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
                C OrderBy(int value) => this;
                static C GetItems() => new();

                void M(C items, C other, int value, int values, int first, int second)
                {
                    var single = items.FilterBy(value)[first][second];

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
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine,
        ExplicitUniqueAttribute = "StaticPathHead"
    )]
    public Task Fix_static_path_acts_as_receiver_while_variable_receiver_hops_all_count() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                C Settings => this;
                C Display => this;
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                static bool IsPositive(int value) => value > 0;

                void M(C items, int first, int second, int value)
                {
                    var range =
                        ↓System.Linq.Enumerable.Range(first, second).Where(IsPositive).ToList↑();

                    var sorted =
                        ↓items.Settings.Display.FilterBy(value).OrderBy↑(value);
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                C Settings => this;
                C Display => this;
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                static bool IsPositive(int value) => value > 0;

                void M(C items, int first, int second, int value)
                {
                    var range =
                        System.Linq.Enumerable.Range(first, second)
                            .Where(IsPositive)
                            .ToList();

                    var sorted =
                        items.Settings
                            .Display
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
    public Task Fix_whitespace_only_dot_name_break_joins_and_protected_name_stays_at_dot_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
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
                    var joined =
                        items.FilterBy(value)
                            .OrderBy(value);

                    var guarded =
                        items.FilterBy(value)
                            . // keep
                            OrderBy(value);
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
        Gaps = Gap.SingleBlankLine,
        ExplicitUniqueAttribute = "NullForgivingHop"
    )]
    public Task Fix_null_forgiving_hops_lead_with_bang_dot_and_split_bang_moves_to_hop_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C? Next => this;
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;

                void M(C items, int value)
                {
                    var threshold =
                        ↓items!.Next!.Next!.FilterBy(value).OrderBy(value).ThenBy↑(value);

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
                C? Next => this;
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;
                C ThenBy(int value) => this;

                void M(C items, int value)
                {
                    var threshold =
                        items!.Next
                            !.Next
                            !.FilterBy(value)
                            .OrderBy(value)
                            .ThenBy(value);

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
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine,
        ExplicitUniqueAttribute = "PointerMemberAccess"
    )]
    public Task Fix_pointer_member_access_hops_lead_with_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
}

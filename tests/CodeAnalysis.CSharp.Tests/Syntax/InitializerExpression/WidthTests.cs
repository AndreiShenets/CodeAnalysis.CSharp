using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InitializerExpression;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(InitializerExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_array_and_collection_length_boundary_without_count_threshold() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Collections.Generic;

            class C
            {
                int[] arrayExactlyFifty =
                    { 10000, 20000, 30000, 40000, 50000, 60000, 7000 };

                int[] manyShortEntries =
                    { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14 };

                List<int> collectionExactlyFifty =
                    new() { 10000, 20000, 30000, 40000, 50000, 60000, 7000 };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(InitializerExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_three_array_entries_at_fifty_one_characters_expand_below_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                long[] values =
                    ↓{ 1000000000000000, 2000000000000000, 30000000000 }↑;
            }
            """,
            """
            class C
            {
                long[] values =
                    {
                        1000000000000000,
                        2000000000000000,
                        30000000000
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(InitializerExpressionSyntax),
            typeof(ImplicitObjectCreationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_three_collection_entries_at_fifty_one_characters_expand_below_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Collections.Generic;

            class C
            {
                List<long> values =
                    ↓new() { 1000000000000000, 2000000000000000, 30000000000 }↑;
            }
            """,
            """
            using System.Collections.Generic;

            class C
            {
                List<long> values =
                    new()
                    {
                        1000000000000000,
                        2000000000000000,
                        30000000000
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(InitializerExpressionSyntax),
            typeof(ObjectCreationExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_three_object_with_and_complex_element_entries_at_fifty_characters() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Collections;

            class Q
            {
                public long First { get; set; }
                public long Second { get; set; }
                public long Third { get; set; }
            }

            record R(long First, long Second, long Third);

            class Table : IEnumerable
            {
                public void Add(long a, long b, long c) { }

                public IEnumerator GetEnumerator() => null!;
            }

            class C
            {
                static R Seed = new(1, 2, 3);

                Q objectExactlyFifty =
                    new Q { First = 10000000, Second = 20000000, Third = 3 };

                R withExactlyFifty =
                    Seed with { First = 10000000, Second = 20000000, Third = 3 };

                Table complexExactlyFifty =
                    new()
                    {
                        { 1000000000000000, 2000000000000000, 3000000000 }
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(InitializerExpressionSyntax),
            typeof(ObjectCreationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_four_object_entries_or_fifty_one_characters_expand_below_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P
            {
                public int A { get; set; }
                public int B { get; set; }
                public int C { get; set; }
                public int D { get; set; }
            }

            class Q
            {
                public long First { get; set; }
                public long Second { get; set; }
                public long Third { get; set; }
            }

            class C
            {
                P fourShort =
                    ↓new P { A = 1, B = 2, C = 3, D = 4 }↑;

                Q fiftyOne =
                    ↓new Q { First = 10000000, Second = 20000000, Third = 30 }↑;
            }
            """,
            """
            class P
            {
                public int A { get; set; }
                public int B { get; set; }
                public int C { get; set; }
                public int D { get; set; }
            }

            class Q
            {
                public long First { get; set; }
                public long Second { get; set; }
                public long Third { get; set; }
            }

            class C
            {
                P fourShort =
                    new P
                    {
                        A = 1,
                        B = 2,
                        C = 3,
                        D = 4
                    };

                Q fiftyOne =
                    new Q
                    {
                        First = 10000000,
                        Second = 20000000,
                        Third = 30
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(InitializerExpressionSyntax),
            typeof(InitializerExpressionSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_four_complex_element_entries_or_fifty_one_characters_expand_below_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Collections;

            class Table : IEnumerable
            {
                public void Add(long a, long b, long c) { }

                public void Add(long a, long b, long c, long d) { }

                public IEnumerator GetEnumerator() => null!;
            }

            class C
            {
                Table value =
                    new()
                    {
                        ↓{ 1, 2, 3, 4 }↑,
                        ↓{ 1000000000000000, 2000000000000000, 30000000000 }↑
                    };
            }
            """,
            """
            using System.Collections;

            class Table : IEnumerable
            {
                public void Add(long a, long b, long c) { }

                public void Add(long a, long b, long c, long d) { }

                public IEnumerator GetEnumerator() => null!;
            }

            class C
            {
                Table value =
                    new()
                    {
                        {
                            1,
                            2,
                            3,
                            4
                        },
                        {
                            1000000000000000,
                            2000000000000000,
                            30000000000
                        }
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(InitializerExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 23,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_body_at_maximum_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(23)
            .VerifyAsync(
                """
                class C
                {
                    int[] values =
                        { 10, 20, 30 };
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(InitializerExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 22,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_overlong_compact_body_expands_in_one_step() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(22)
            .VerifyAsync(
                """
                class C
                {
                    int[] values =
                        ↓{ 10, 20, 30 }↑;
                }
                """,
                """
                class C
                {
                    int[] values =
                        {
                            10,
                            20,
                            30
                        };
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(InitializerExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joinable_entry_break_in_overwidth_array_initializer_expands_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    int[] a ↓= { -
                        1000000000, 2000000000, 1000000000, 2000000000, 1000 }↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    int[] a =
                        {
                            -1000000000,
                            2000000000,
                            1000000000,
                            2000000000,
                            1000
                        };
                }
            }
            """
        );
}

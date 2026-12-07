using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CollectionExpression;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(CollectionExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_length_boundary_without_count_threshold() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                long[] exactlyFifty =
                    [1000000000000000, 2000000000000000, 300000000000];

                int[] manyShortEntries =
                    [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CollectionExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_three_entries_at_fifty_one_characters_expand_below_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                long[] values =
                    ↓[1000000000000000, 2000000000000000, 3000000000000]↑;
            }
            """,
            """
            class C
            {
                long[] values =
                    [
                        1000000000000000,
                        2000000000000000,
                        3000000000000
                    ];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CollectionExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 21,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_collection_at_maximum_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(21)
            .VerifyAsync(
                """
                class C
                {
                    int[] values =
                        [10, 20, 30];
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(CollectionExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 20,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_overlong_compact_collection_expands_in_one_step() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    int[] values =
                        ↓[10, 20, 30]↑;
                }
                """,
                """
                class C
                {
                    int[] values =
                        [
                            10,
                            20,
                            30
                        ];
                }
                """
            );
}

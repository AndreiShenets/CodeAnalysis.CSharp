using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CollectionExpression;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(CollectionExpressionSyntax),
            typeof(ArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_separated_argument_collection_uses_argument_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int[] values)
                {
                    M(
                        ↓[1,
                        2]↑
                    );
                }
            }
            """,
            """
            class C
            {
                void M(int[] values)
                {
                    M(
                        [
                            1,
                            2
                        ]
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CollectionExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_inline_return_collection_uses_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[] M()
                {
                    return ↓[1,
                        2]↑;
                }
            }
            """,
            """
            class C
            {
                int[] M()
                {
                    return [
                        1,
                        2
                    ];
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CollectionExpressionSyntax),
            typeof(ArgumentSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joinable_break_in_long_collection_argument_expands_at_argument_level_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int[] veryLongVariableNamesX) =>
                    F↓([1000000000, 2000000000, ..
                        veryLongVariableNamesX], 1)↑;

                void F(int[] a, int b) { }
            }
            """,
            """
            class C
            {
                void M(int[] veryLongVariableNamesX) =>
                    F(
                        [
                            1000000000,
                            2000000000,
                            .. veryLongVariableNamesX
                        ],
                        1
                    );

                void F(int[] a, int b) { }
            }
            """
        );
}

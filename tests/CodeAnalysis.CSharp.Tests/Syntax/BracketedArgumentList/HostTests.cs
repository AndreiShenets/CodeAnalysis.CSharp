using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BracketedArgumentList;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(BracketedArgumentListSyntax),
            typeof(ElementAccessExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_list_on_continued_hop_line_uses_hop_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C this[int first, int second] => this;
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;

                void M(C items, int value, int first, int second)
                {
                    var selected =
                        items
                            .FilterBy(value)↓[first,
                            second]↑
                            .OrderBy(value);
                }
            }
            """,
            """
            class C
            {
                C this[int first, int second] => this;
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;

                void M(C items, int value, int first, int second)
                {
                    var selected =
                        items
                            .FilterBy(value)[
                                first,
                                second
                            ]
                            .OrderBy(value);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(BracketedArgumentListSyntax),
            typeof(ImplicitElementAccessSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_implicit_element_access_list_chops_at_initializer_entry_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int this[int first, int second] { get => 0; set { } }

                static C Create(int first, int second) =>
                    new C
                    {
                        ↓[first,
                        second] = 1↑
                    };
            }
            """,
            """
            class C
            {
                int this[int first, int second] { get => 0; set { } }

                static C Create(int first, int second) =>
                    new C
                    {
                        [
                            first,
                            second
                        ]
                            = 1
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(BracketedArgumentListSyntax),
            typeof(VariableDeclaratorSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_fixed_size_buffer_list_chops_at_declarator_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe struct S
                {
                    fixed int buffer↓[4
                    ]↑;
                }
                """,
                """
                unsafe struct S
                {
                    fixed int buffer[
                        4
                    ];
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BracketedArgumentListSyntax),
            typeof(ElementAccessExpressionSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_hop_list_chops_when_its_argument_chain_has_two_call_segments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C this[C other] => this;
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;

                void M(C items, C other, int value)
                {
                    var nested =
                        items
                            .FilterBy(value)↓[other.FilterBy(value).OrderBy(value)]↑
                            .OrderBy(value);
                }
            }
            """,
            """
            class C
            {
                C this[C other] => this;
                C FilterBy(int value) => this;
                C OrderBy(int value) => this;

                void M(C items, C other, int value)
                {
                    var nested =
                        items
                            .FilterBy(value)[
                                other.FilterBy(value).OrderBy(value)
                            ]
                            .OrderBy(value);
                }
            }
            """
        );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArgumentList;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(ObjectCreationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_attached_list_inherits_continued_component_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    object value = new
                        System.Tuple<
                            int
                        >↓(
                1)↑;
                }
                """,
                """
                class C
                {
                    object value = new
                        System.Tuple<
                            int
                        >(
                            1
                        );
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(ImplicitObjectCreationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_detached_list_uses_continuation_baseline_and_preserves_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    System.Tuple<int> value = new
                        ↓(
                1)↑ /* exterior */;
                }
                """,
                """
                class C
                {
                    System.Tuple<int> value = new
                        (
                            1
                        ) /* exterior */;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(ConstructorInitializerSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_argument_starts_preserve_named_ref_in_out_and_declaration_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class B
                {
                    protected B(ref int first, in int second, out int third) => third = 0;
                }

                class C : B
                {
                    C(ref int value)
                        : base↓(
                first: ref value, second: in value, third: out int ignored)↑
                    { }
                }
                """,
                """
                class B
                {
                    protected B(ref int first, in int second, out int third) => third = 0;
                }

                class C : B
                {
                    C(ref int value)
                        : base(
                            first: ref value,
                            second: in value,
                            third: out int ignored
                        )
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(BracketedArgumentListSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_list_boundaries_preserve_enclosing_delimiters_and_exterior_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    int value = (new int[3])[

                        System.Math.Max↓(
                0, 1)↑

                      ];
                }
                """,
                """
                class C
                {
                    int value = (new int[3])[

                        System.Math.Max(
                            0,
                            1
                        )

                      ];
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(ObjectCreationExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_when_only_preceding_component_is_multiline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                object value = new System.Tuple<
                    int
                >(1);

                object omitted = new object { };
            }
            """
        );
}

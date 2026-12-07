using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArgumentList;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(ObjectCreationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_list_boundaries_use_attached_or_detached_opener_baseline_and_preserve_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    object attached =
                        new // keep
                            System.Tuple<
                                int
                            >↓(
                1)↑;

                    object detached =
                        new System.Tuple<int> // keep
                            ↓(
                1)↑ /* exterior */;
                }
                """,
                """
                class C
                {
                    object attached =
                        new // keep
                            System.Tuple<
                                int
                            >(
                                1
                            );

                    object detached =
                        new System.Tuple<int> // keep
                            (
                                1
                            ) /* exterior */;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(ConstructorInitializerSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_argument_starts_preserve_named_ref_in_out_and_declaration_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(CheckedExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_list_boundaries_compose_inside_expanding_checked_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    int value =
                        ↓checked(

                            System.Math.Max(
                0, 1)

                          )↑;
                }
                """,
                """
                class C
                {
                    int value =
                        checked(
                            System.Math.Max(
                                0,
                                1
                            )
                        );
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(ObjectCreationExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task No_diagnostic_when_only_preceding_component_is_multiline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                object value =
                    new System.Tuple<
                        int
                    >(1);

                object omitted = new object { };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(InvocationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_predicted_multiline_lambda_argument_chops_list_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(System.Func<int, int> f)
                {
                    M↓(x => { return x; })↑;
                }
            }
            """,
            """
            class C
            {
                void M(System.Func<int, int> f)
                {
                    M(
                        x =>
                        {
                            return x;
                        }
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(InvocationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_lambda_argument_that_fits_after_chain_breaks_stays_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                int M(int[] items)
                {
                    var first ↓= items.Where(item => item > 0).Select(item => item + 1).Where(item => item < 1000000000000).OrderBy(item => item).First()↑;

                    return first;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                int M(int[] items)
                {
                    var first =
                        items.Where(item => item > 0)
                            .Select(item => item + 1)
                            .Where(item => item < 1000000000000)
                            .OrderBy(item => item)
                            .First();

                    return first;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(InvocationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_multiline_lambda_argument_in_authored_multiline_chain_places_list_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    int M(C items)
                    {
                        return ↓items.Where↑↓(item =>
                            1)↑
                            .First();
                    }

                    C Where(System.Func<int, int> f) => this;

                    int First() => 0;
                }
                """,
                """
                class C
                {
                    int M(C items)
                    {
                        return items
                            .Where(
                                item =>
                                    1
                            )
                            .First();
                    }

                    C Where(System.Func<int, int> f) => this;

                    int First() => 0;
                }
                """
            );
}

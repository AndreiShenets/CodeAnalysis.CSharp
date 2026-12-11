using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.MemberAccessExpression;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(ExpressionStatementSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 49
    )]
    public Task No_diagnostic_for_full_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(49)
            .VerifyAsync(
                """
                class C
                {
                    C source;
                    int first;
                    int second;

                    C Filter(int v) => this;
                    C Sort(int a, int b) => this;

                    void M()
                    {
                        source.Filter(first).Sort(first, second);
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(ExpressionStatementSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 36
    )]
    public Task Fix_over_width_static_path_call_chops_its_list_and_keeps_dots() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                class C
                {
                    int first;
                    int second;

                    void M()
                    {
                        System.Math.Max↓(first, second)↑;
                    }
                }
                """,
                """
                class C
                {
                    int first;
                    int second;

                    void M()
                    {
                        System.Math.Max(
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
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 45
    )]
    public Task Fix_over_width_call_chain_breaks_dots_before_chopping_a_fitting_final_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                class C
                {
                    C source;
                    int first;
                    int second;

                    C Filter(int v) => this;
                    C Sort(int a, int b) => this;

                    void M()
                    {
                        ↓source.Filter(first).Sort↑(first, second);
                    }
                }
                """,
                """
                class C
                {
                    C source;
                    int first;
                    int second;

                    C Filter(int v) => this;
                    C Sort(int a, int b) => this;

                    void M()
                    {
                        source.Filter(first)
                            .Sort(first, second);
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(ExpressionStatementSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 32
    )]
    public Task Fix_over_width_first_hop_line_moves_first_hop_before_chopping_its_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                class C
                {
                    C source;
                    int first;
                    int firstValue;

                    C Filter(int v) => this;
                    C Sort(int a) => this;

                    void M()
                    {
                        ↓source.Filter(firstValue).Sort↑(first);
                    }
                }
                """,
                """
                class C
                {
                    C source;
                    int first;
                    int firstValue;

                    C Filter(int v) => this;
                    C Sort(int a) => this;

                    void M()
                    {
                        source
                            .Filter(firstValue)
                            .Sort(first);
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(ExpressionStatementSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Multiple,
        MaxLineLength = 31
    )]
    public Task Fix_over_width_hop_line_chops_its_own_list_after_dots_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(31)
            .VerifyAsync(
                """
                class C
                {
                    C source;
                    int first;
                    int second;

                    C Filter(int v) => this;

                    C Sort(int a, int b) =>
                        this;

                    void M()
                    {
                        ↓source.Filter(first).Sort(first, second).Filter↑(first);
                    }
                }
                """,
                """
                class C
                {
                    C source;
                    int first;
                    int second;

                    C Filter(int v) => this;

                    C Sort(int a, int b) =>
                        this;

                    void M()
                    {
                        source.Filter(first)
                            .Sort(
                                first,
                                second
                            )
                            .Filter(first);
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above
    )]
    public Task Fix_over_width_with_empty_final_list_breaks_dots_without_chopping_fitting_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C this[int first, int second, int third] => this;
                C GetClients(int first, int second, int third) => this;
                object GetValue() => this;

                void M(C service, int firstArgument, int secondArgument, int thirdArgument)
                {
                    var value ↓= service.GetClients(firstArgument, secondArgument, thirdArgument)[firstArgument, secondArgument, thirdArgument].GetValue()↑;
                }
            }
            """,
            """
            class C
            {
                C this[int first, int second, int third] => this;
                C GetClients(int first, int second, int third) => this;
                object GetValue() => this;

                void M(C service, int firstArgument, int secondArgument, int thirdArgument)
                {
                    var value =
                        service
                            .GetClients(firstArgument, secondArgument, thirdArgument)[firstArgument, secondArgument, thirdArgument]
                            .GetValue();
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(ConditionalExpressionSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_two_call_three_segment_chain_over_50_expands_while_50_stays_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static C Structural(int indentCount, bool breakRequired) => new();
                C WithCommentIndent(int indentCount) => this;
                C FilterBy(int first, int second) => this;
                C OrderBy(int first, int second) => this;

                C M(C items, bool expanded, int indentCount, int value, int first)
                {
                    var exact = items.FilterBy(value, first).OrderBy(value, first);

                    return expanded
                        ? Structural(indentCount, breakRequired: true)
                        : ↓C.Structural(indentCount, breakRequired: false).WithCommentIndent↑(indentCount + 1);
                }
            }
            """,
            """
            class C
            {
                static C Structural(int indentCount, bool breakRequired) => new();
                C WithCommentIndent(int indentCount) => this;
                C FilterBy(int first, int second) => this;
                C OrderBy(int first, int second) => this;

                C M(C items, bool expanded, int indentCount, int value, int first)
                {
                    var exact = items.FilterBy(value, first).OrderBy(value, first);

                    return expanded
                        ? Structural(indentCount, breakRequired: true)
                        : C.Structural(indentCount, breakRequired: false)
                            .WithCommentIndent(indentCount + 1);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(ExpressionStatementSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 70,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "SingleTerminalCallPropertyPathWidth"
    )]
    public Task Fix_single_terminal_call_property_path_chops_arguments_for_width_and_expands_over_50_prefix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(70)
            .VerifyAsync(
                """
                class C
                {
                    C TestState => this;
                    C AdditionalReferences => this;
                    C VeryLongPropertyName => this;
                    C AnotherLongProperty2 => this;
                    void Add(string value) { }

                    void M(C test, string veryLongArgumentValueName)
                    {
                        test.TestState.AdditionalReferences.Add↓(veryLongArgumentValueName)↑;

                        ↓test.VeryLongPropertyName.AnotherLongProperty2.Add↑(veryLongArgumentValueName);
                    }
                }
                """,
                """
                class C
                {
                    C TestState => this;
                    C AdditionalReferences => this;
                    C VeryLongPropertyName => this;
                    C AnotherLongProperty2 => this;
                    void Add(string value) { }

                    void M(C test, string veryLongArgumentValueName)
                    {
                        test.TestState.AdditionalReferences.Add(
                            veryLongArgumentValueName
                        );

                        test.VeryLongPropertyName
                            .AnotherLongProperty2
                            .Add(veryLongArgumentValueName);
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
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_static_call_head_two_hop_chain_within_50_head_and_70_total() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Linq;
            using System.Net;
            using System.Threading.Tasks;

            class Assertion
            {
                public Task IsEqualTo(object value) => Task.CompletedTask;
            }

            static class Assert
            {
                public static Assertion That(object value) => new();
            }

            class Response
            {
                public HttpStatusCode StatusCode => HttpStatusCode.OK;
            }

            class C
            {
                static bool IsValidValue(int value) => value > 0;

                async Task M(Response response, int firstIndex, int itemSize)
                {
                    await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
                    System.Linq.Enumerable.Range(firstIndex, itemSize).Where(IsValidValue);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(ExpressionStatementSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Multiple
    )]
    public Task Fix_static_call_head_over_50_splits_head_and_total_over_70_breaks_second_hop() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;
            using System.Linq;
            using System.Threading.Tasks;

            class Assertion
            {
                public Task IsEqualTo(object value) => Task.CompletedTask;
            }

            static class Assert
            {
                public static Assertion That(object value) => new();
            }

            class Configuration
            {
                public TimeSpan DefaultTimeout => TimeSpan.FromSeconds(30);
            }

            class C
            {
                static bool IsPositive(int value) => value > 0;
                static bool IsValidNumber(int value) => value > 0;

                async Task M(
                    Configuration configuration,
                    object response,
                    object expectedDefaultHttpResponseMessageStatus,
                    int firstIndex,
                    int itemSize,
                    int itemCount
                )
                {
                    ↓System.Linq.Enumerable.Range(firstIndex, itemCount).Where↑(IsPositive);

                    ↓System.Linq.Enumerable.Range(firstIndex, itemSize).Where↑(IsValidNumber);

                    await ↓Assert.That(configuration.DefaultTimeout.TotalMilliseconds).IsEqualTo↑(30000);

                    await ↓Assert.That(response).IsEqualTo↑(expectedDefaultHttpResponseMessageStatus);
                }
            }
            """,
            """
            using System;
            using System.Linq;
            using System.Threading.Tasks;

            class Assertion
            {
                public Task IsEqualTo(object value) => Task.CompletedTask;
            }

            static class Assert
            {
                public static Assertion That(object value) => new();
            }

            class Configuration
            {
                public TimeSpan DefaultTimeout => TimeSpan.FromSeconds(30);
            }

            class C
            {
                static bool IsPositive(int value) => value > 0;
                static bool IsValidNumber(int value) => value > 0;

                async Task M(
                    Configuration configuration,
                    object response,
                    object expectedDefaultHttpResponseMessageStatus,
                    int firstIndex,
                    int itemSize,
                    int itemCount
                )
                {
                    System.Linq.Enumerable
                        .Range(firstIndex, itemCount)
                        .Where(IsPositive);

                    System.Linq.Enumerable.Range(firstIndex, itemSize)
                        .Where(IsValidNumber);

                    await Assert
                        .That(configuration.DefaultTimeout.TotalMilliseconds)
                        .IsEqualTo(30000);

                    await Assert.That(response)
                        .IsEqualTo(expectedDefaultHttpResponseMessageStatus);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(MemberAccessExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 42
    )]
    public Task Fix_over_width_generic_call_head_expands_and_breaks_trailing_hop() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                class C
                {
                    C Create<A, B>(int v) => this;
                    C Next() => this;

                    void M(int first)
                    {
                        var result =
                            Create<string, string>↓(first)↑.Next();
                    }
                }
                """,
                """
                class C
                {
                    C Create<A, B>(int v) => this;
                    C Next() => this;

                    void M(int first)
                    {
                        var result =
                            Create<string, string>(
                                first
                            )
                            .Next();
                    }
                }
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InvocationExpression;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(InvocationExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task Fix_callee_opener_join_precedes_argument_list_width_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓string.Concat
                            ("first", "second")↑;
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        string.Concat(
                            "first",
                            "second"
                        );
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(InvocationExpressionSyntax),
            typeof(ExpressionStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 36
        )
    ]
    public Task Fix_generic_callee_keeps_attached_opener_while_argument_list_chops() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                class C
                {
                    static int J<T>(T a, T b) => 0;

                    void M()
                    {
                        J<string>↓("first", "second")↑;
                    }
                }
                """,
                """
                class C
                {
                    static int J<T>(T a, T b) => 0;

                    void M()
                    {
                        J<string>(
                            "first",
                            "second"
                        );
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(InvocationExpressionSyntax),
            typeof(ArgumentSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task Fix_nested_chain_in_chopped_argument_uses_argument_level_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    C FilterBy(C c) => this;
                    C OrderBy(int k) => this;
                    C Settings => this;

                    void M(C items, C other, int key)
                    {
                        var nested ↓= items.FilterBy(other.Settings.OrderBy(key)).OrderBy(key)↑;
                    }
                }
                """,
                """
                class C
                {
                    C FilterBy(C c) => this;
                    C OrderBy(int k) => this;
                    C Settings => this;

                    void M(C items, C other, int key)
                    {
                        var nested =
                            items
                                .FilterBy(
                                    other.Settings
                                        .OrderBy(key)
                                )
                                .OrderBy(key);
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(InvocationExpressionSyntax),
            typeof(MemberAccessExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 35
        )
    ]
    public Task Fix_block_lambda_argument_expansion_moves_hop_and_keeps_its_arguments_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓Foo(x => { return x; }).Bar↑(1, 2);
                    }

                    C Foo(System.Func<int, int> f)
                        => this;

                    void Bar(int a, int b)
                    { }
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

                    C Foo(System.Func<int, int> f)
                        => this;

                    void Bar(int a, int b)
                    { }
                }
                """
            );
}

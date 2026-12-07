using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InvocationExpression;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(InvocationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_predicted_lambda_body_expansion_places_value_and_arguments_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static int N(System.Func<int> f) => 0;

                void M()
                {
                    int value ↓= N(() => { return 0; })↑;
                }
            }
            """,
            """
            class C
            {
                static int N(System.Func<int> f) => 0;

                void M()
                {
                    int value =
                        N(
                            () =>
                            {
                                return 0;
                            }
                        );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(InvocationExpressionSyntax),
            typeof(ArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_argument_list_break_keeps_host_arguments_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int Bar(int x) => x;

                int Foo(int x) => x;

                void M()
                {
                    Bar(↓Foo
                        (1)↑);
                }
            }
            """,
            """
            class C
            {
                int Bar(int x) => x;

                int Foo(int x) => x;

                void M()
                {
                    Bar(Foo(1));
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(InvocationExpressionSyntax),
            typeof(SwitchExpressionArmSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_opener_after_leading_switch_arm_arrow_continues_the_arrow_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    int M(int n) =>
                        n switch
                        {
                            _
                                => ↓N // c
                                (n)↑
                        };

                    int N(int n) => n;
                }
                """,
                """
                class C
                {
                    int M(int n) =>
                        n switch
                        {
                            _
                                => N // c
                                    (n)
                        };

                    int N(int n) => n;
                }
                """
            );
}

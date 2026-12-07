using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AssignmentExpression;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(AssignmentExpressionSyntax),
            typeof(ArgumentSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_argument_assignment_right_uses_argument_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static int N(int value) => value;

                void M(int a)
                {
                    N(
                        ↓a =

                      1↑
                    );
                }
            }
            """,
            """
            class C
            {
                static int N(int value) => value;

                void M(int a)
                {
                    N(
                        a =
                            1
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AssignmentExpressionSyntax),
            typeof(ConditionalAccessExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_null_conditional_assignment_right_uses_access_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int X;

                void M(C c)
                {
                    c?↓.X +=

                  1↑;
                }
            }
            """,
            """
            class C
            {
                int X;

                void M(C c)
                {
                    c?.X +=
                        1;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AssignmentExpressionSyntax),
            typeof(InterpolationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 22
        )
    ]
    public Task Fix_chained_assignment_in_expanding_interpolation_continues_targets_one_level_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(22)
            .VerifyAsync(
                """
                class C
                {
                    int x;
                    int y;

                    string M() ↓=> $"{x = y = 1}"↑;
                }
                """,
                """
                class C
                {
                    int x;
                    int y;

                    string M() =>
                        $"{
                            x = y = 1
                        }";
                }
                """
            );
}

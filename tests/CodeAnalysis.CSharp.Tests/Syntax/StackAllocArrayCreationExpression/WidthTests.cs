using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.StackAllocArrayCreationExpression;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(StackAllocArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task Fix_joinable_array_rank_break_keeps_rank_compact_after_initializer_moves_below_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M(int first, int second)
                    {
                        System.Span<int> s ↓= stackalloc int

                            [2] { first, second }↑;
                    }
                }
                """,
                """
                class C
                {
                    void M(int first, int second)
                    {
                        System.Span<int> s =
                            stackalloc int[2]
                            {
                                first,
                                second
                            };
                    }
                }
                """
            );
}

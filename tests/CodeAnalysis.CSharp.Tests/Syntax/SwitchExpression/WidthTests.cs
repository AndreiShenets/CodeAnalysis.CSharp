using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SwitchExpression;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(SwitchExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 35
        )
    ]
    public Task Fix_overwidth_compact_switch_chops_single_line_arms_without_blank_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                class C
                {
                    string M(int x)
                    {
                        return ↓x switch { 1 => "a", 2 => "b" }↑;
                    }
                }
                """,
                """
                class C
                {
                    string M(int x)
                    {
                        return x switch
                        {
                            1 => "a",
                            2 => "b"
                        };
                    }
                }
                """
            );
}

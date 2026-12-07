using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParenthesizedPattern;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ParenthesizedPatternSyntax),
            typeof(BinaryPatternSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_right_operand_after_leading_operator_uses_operator_level_as_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        ↓< 0 or (> 100 and < 200 and not 150 and not 175)↑
                            => "a",

                        _ => "b"
                    };
            }
            """,
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        < 0
                        or (
                            > 100
                            and < 200
                            and not 150
                            and not 175
                        )
                            => "a",

                        _ => "b"
                    };
            }
            """
        );
}

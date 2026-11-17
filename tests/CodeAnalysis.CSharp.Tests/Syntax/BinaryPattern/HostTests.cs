using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BinaryPattern;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(BinaryPatternSyntax),
        typeof(IsPatternExpressionSyntax),
        AssertionKind.Fix,
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_operators_after_leading_is_align_with_is() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool IsInRange(int value)
                {
                    return value
                        is ↓> 0 and < 10 or > 100 and < 200↑;
                }
            }
            """,
            """
            class C
            {
                bool IsInRange(int value)
                {
                    return value
                        is > 0
                        and < 10
                        or > 100
                        and < 200;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BinaryPatternSyntax),
        typeof(ParenthesizedPatternSyntax),
        AssertionKind.Fix,
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_operators_after_inline_first_operand_use_one_more_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        not (↓> 0 and < 10 and not 3 and not 7↑)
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
                        not (> 0
                            and < 10
                            and not 3
                            and not 7)
                            => "a",

                        _ => "b"
                    };
            }
            """
        );
}

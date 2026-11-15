using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SwitchExpression;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(SwitchExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_predicted_multiline_switch_moves_below_equals_and_chops_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int x)
                {
                    string value ↓= x switch { 1 => "a", _ => "b" }↑;
                }
            }
            """,
            """
            class C
            {
                void M(int x)
                {
                    string value =
                        x switch
                        {
                            1 => "a",
                            _ => "b"
                        };
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(SwitchExpressionSyntax),
        typeof(ReturnStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_inline_switch_after_return_places_braces_at_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x)
                {
                    return ↓x switch {
                        1 => "a",
                        _ => "b"
                    }↑;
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
                        _ => "b"
                    };
                }
            }
            """
        );
}

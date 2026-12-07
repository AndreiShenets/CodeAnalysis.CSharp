using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.WhenClause;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(WhenClauseSyntax),
            typeof(SwitchExpressionArmSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_arm_multiline_condition_starts_below_separated_when_at_clause_level_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        int n
                            ↓when n < 0
                                || n > 999↑
                            => "outside",

                        _ => "other"
                    };
            }
            """,
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        int n
                            when
                                n < 0
                                || n > 999
                            => "outside",

                        _ => "other"
                    };
            }
            """
        );
}

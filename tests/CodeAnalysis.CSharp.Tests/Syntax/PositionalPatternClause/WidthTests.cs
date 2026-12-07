using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PositionalPatternClause;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(PositionalPatternClauseSyntax),
            typeof(SwitchExpressionArmSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_fifty_characters_without_count_threshold() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                string Fifty((int, int, int, int, int) values) =>
                    values switch
                    {
                        (1000000000, 2000000000, 300000000, 400000000, 50) => "fifty",
                        _ => "other"
                    };

                string Many((int, int, int, int, int, int, int) values) =>
                    values switch
                    {
                        (1, 2, 3, 4, 5, 6, 7) => "seven short entries",
                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PositionalPatternClauseSyntax),
            typeof(SwitchExpressionArmSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_fifty_one_characters_expand_below_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M((int, int, int, int, int) values) =>
                    values switch
                    {
                        ↓(1000000000, 2000000000, 300000000, 400000000, 500) => "a"↑,

                        _ => "b"
                    };
            }
            """,
            """
            class C
            {
                string M((int, int, int, int, int) values) =>
                    values switch
                    {
                        (
                            1000000000,
                            2000000000,
                            300000000,
                            400000000,
                            500
                        )
                            => "a",

                        _ => "b"
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PositionalPatternClauseSyntax),
            typeof(SwitchExpressionArmSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_overlong_compact_clause_below_threshold() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    public (int, int) values;

                    string M() =>
                        values switch
                        {
                            (10000000, 20000000)
                                => "a",

                            _ => "b"
                        };
                }
                """
            );
}

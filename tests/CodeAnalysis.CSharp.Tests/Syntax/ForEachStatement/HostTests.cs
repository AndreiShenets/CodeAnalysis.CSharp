using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ForEachStatement;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ForEachStatementSyntax),
            typeof(GlobalStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_top_level_foreach_chops_embedded_statement_from_root_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                ↓foreach (var arg in args) break;↑
                """,
                """
                foreach (var arg in args)
                    break;
                """
            );

    [Test]
    [
        TestArea(
            typeof(ForEachStatementSyntax),
            typeof(ForEachStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_nested_unbraced_foreach_uses_outer_body_level_as_its_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int[][] rows)
                {
                    ↓foreach (var row in rows) foreach (int item in row) continue;↑
                }
            }
            """,
            """
            class C
            {
                void M(int[][] rows)
                {
                    foreach (var row in rows)
                        foreach (int item in row)
                            continue;
                }
            }
            """
        );
}

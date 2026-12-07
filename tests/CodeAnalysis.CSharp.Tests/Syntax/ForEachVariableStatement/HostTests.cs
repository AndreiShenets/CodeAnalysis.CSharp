using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ForEachVariableStatement;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ForEachVariableStatementSyntax),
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
                ↓foreach (var (index, arg) in new[] { (0, "a") }) break;↑
                """,
                """
                foreach (var (index, arg) in new[] { (0, "a") })
                    break;
                """
            );

    [Test]
    [
        TestArea(
            typeof(ForEachVariableStatementSyntax),
            typeof(ForEachVariableStatementSyntax),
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
                void M((int, string)[] pairs)
                {
                    ↓foreach (var (key, _) in pairs) foreach ((_, var value) in pairs) continue;↑
                }
            }
            """,
            """
            class C
            {
                void M((int, string)[] pairs)
                {
                    foreach (var (key, _) in pairs)
                        foreach ((_, var value) in pairs)
                            continue;
                }
            }
            """
        );
}

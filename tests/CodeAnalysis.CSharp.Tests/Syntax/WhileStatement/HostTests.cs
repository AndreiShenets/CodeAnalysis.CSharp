using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.WhileStatement;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(WhileStatementSyntax),
            typeof(GlobalStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_top_level_while_chops_embedded_statement_from_root_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                ↓while (args.Length > 0) break;↑
                """,
                """
                while (args.Length > 0)
                    break;
                """
            );

    [Test]
    [
        TestArea(
            typeof(WhileStatementSyntax),
            typeof(WhileStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_nested_unbraced_while_uses_outer_body_level_as_its_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓while (a) while (b) continue;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    while (a)
                        while (b)
                            continue;
                }
            }
            """
        );
}

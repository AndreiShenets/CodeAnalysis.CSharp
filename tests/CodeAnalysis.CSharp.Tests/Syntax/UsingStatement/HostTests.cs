using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.UsingStatement;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(UsingStatementSyntax),
            typeof(GlobalStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_top_level_using_chops_embedded_statement_from_root_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                ↓using (System.IO.Stream s = System.IO.Stream.Null) s.Flush();↑
                """,
                """
                using (System.IO.Stream s = System.IO.Stream.Null)
                    s.Flush();
                """
            );

    [Test]
    [
        TestArea(
            typeof(UsingStatementSyntax),
            typeof(WhileStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_using_nested_in_unbraced_while_uses_outer_body_level_as_its_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, System.IDisposable d)
                {
                    while (a)
                        ↓using (d) d.Dispose();↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, System.IDisposable d)
                {
                    while (a)
                        using (d)
                            d.Dispose();
                }
            }
            """
        );
}

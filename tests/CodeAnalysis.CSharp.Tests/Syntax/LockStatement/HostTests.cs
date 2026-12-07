using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.LockStatement;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(LockStatementSyntax),
            typeof(GlobalStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_top_level_lock_chops_embedded_statement_from_root_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                ↓lock (args) System.GC.KeepAlive(args);↑
                """,
                """
                lock (args)
                    System.GC.KeepAlive(args);
                """
            );

    [Test]
    [
        TestArea(
            typeof(LockStatementSyntax),
            typeof(WhileStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_lock_nested_in_unbraced_while_uses_outer_body_level_as_its_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, object b)
                {
                    while (a)
                        ↓lock (b) M(a, b);↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, object b)
                {
                    while (a)
                        lock (b)
                            M(a, b);
                }
            }
            """
        );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.LockStatement;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(LockStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.At,
        Items = ItemCount.Single,
        MaxLineLength = 28
    )]
    public Task No_diagnostic_for_header_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                class C
                {
                    object syncRoot;

                    void M()
                    {
                        lock (this.syncRoot)
                            return;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(LockStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Single,
        MaxLineLength = 27
    )]
    public Task Fix_header_one_above_limit_breaks_after_open_paren_and_before_close_paren() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                class C
                {
                    object syncRoot;

                    void M()
                    {
                        ↓lock (this.syncRoot)
                            return;↑
                    }
                }
                """,
                """
                class C
                {
                    object syncRoot;

                    void M()
                    {
                        lock (
                            this.syncRoot
                        )
                            return;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(LockStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        Items = ItemCount.Single,
        MaxLineLength = 26
    )]
    public Task No_diagnostic_for_unavoidable_expression_width_after_break() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                class C
                {
                    void M(object aa)
                    {
                        lock (
                            (((((((aa)))))))
                        )
                            return;
                    }
                }
                """
            );
}

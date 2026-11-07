using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TryStatement;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(TryStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        Items = ItemCount.Single,
        MaxLineLength = 60
    )]
    public Task No_diagnostic_for_compact_try_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        try { } catch (System.InvalidOperationException) { }
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TryStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Single,
        MaxLineLength = 59
    )]
    public Task Fix_compact_try_one_above_limit_separates_block_and_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(59)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓try { } catch (System.InvalidOperationException) { }↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        try
                        { }
                        catch (System.InvalidOperationException) { }
                    }
                }
                """
            );
}

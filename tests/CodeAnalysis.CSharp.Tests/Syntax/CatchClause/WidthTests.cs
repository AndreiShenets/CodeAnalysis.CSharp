using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CatchClause;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(CatchClauseSyntax),
        typeof(TryStatementSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        Items = ItemCount.Single,
        MaxLineLength = 60
    )]
    public Task No_diagnostic_for_inline_filter_and_block_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        try
                        { }
                        catch (System.Exception e) when (e.Data != null) { }
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(CatchClauseSyntax),
        typeof(TryStatementSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Single,
        MaxLineLength = 59
    )]
    public Task Fix_one_above_limit_moves_only_compact_block_below() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(59)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        try
                        { }
                        ↓catch (System.Exception e) when (e.Data != null) { }↑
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
                        catch (System.Exception e) when (e.Data != null)
                        { }
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(CatchClauseSyntax),
        typeof(TryStatementSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Single,
        MaxLineLength = 55
    )]
    public Task Fix_still_over_width_after_block_move_moves_when_to_catch_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(55)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        try
                        { }
                        ↓catch (System.Exception e) when (e.Data != null) { }↑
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
                        catch (System.Exception e)
                            when (e.Data != null)
                        { }
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(CatchClauseSyntax),
        typeof(TryStatementSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        Items = ItemCount.Single,
        MaxLineLength = 30
    )]
    public Task No_diagnostic_for_unavoidable_width_after_when_moves() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        try
                        { }
                        catch (System.Exception e)
                            when (e.Data != null)
                        { }
                    }
                }
                """
            );
}

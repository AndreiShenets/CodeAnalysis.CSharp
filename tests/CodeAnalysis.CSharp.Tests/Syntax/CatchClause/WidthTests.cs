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
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.At,
        Items = ItemCount.Single,
        MaxLineLength = 56
    )]
    public Task No_diagnostic_for_inline_filter_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(56)
            .VerifyAsync(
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
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Single,
        MaxLineLength = 55
    )]
    public Task Fix_inline_filter_one_above_limit_moves_when_to_catch_baseline_plus_one() =>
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
                        ↓catch (System.Exception e) when (e.Data != null)
                        { }↑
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
        Trigger.CompactExpansionThreshold,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_for_inline_filter_header_at_fifty_characters() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    try
                    { }
                    catch (System.Exception e) when (e.Source != null)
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
        Trigger.CompactExpansionThreshold,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public Task Fix_inline_filter_header_at_fifty_one_characters_moves_when_below_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    try
                    { }
                    ↓catch (System.Exception e) when (e.Message != null)
                    { }↑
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
                        when (e.Message != null)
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
        Trigger.CompactExpansionThreshold,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.Below,
        Items = ItemCount.Single,
        ExplicitUniqueAttribute = "Inline tab counts as indent_size toward filter header text"
    )]
    public Task Fix_inline_tab_counts_as_indent_size_toward_inline_filter_header_length() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    try
                    { }
                    ↓catch (System.Exception e)	when (e.Source != null)
                    { }↑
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
                        when (e.Source != null)
                    { }
                }
            }
            """
        );
}

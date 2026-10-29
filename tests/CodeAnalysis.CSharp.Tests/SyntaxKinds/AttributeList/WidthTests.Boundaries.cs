using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.AttributeList;

public partial class WidthTests
{
    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        MaxLineLength = 38
    )]
    public Task No_diagnostic_for_internal_line_one_below_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                [assembly: System.CLSCompliant(true)]
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 37
    )]
    public Task No_diagnostic_for_internal_line_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(37)
            .VerifyAsync(
                """
                [assembly: System.CLSCompliant(true)]
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 36
    )]
    public Task Fix_internal_line_one_above_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                ↓[assembly: System.CLSCompliant(true)]↑
                """,
                """
                [assembly:
                    System.CLSCompliant(true)
                ]
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 39,
        IndentSize = 3
    )]
    [Skip("Deferred pending shared tab-width coverage consolidation: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task No_diagnostic_for_inline_tab_at_configured_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentSize(3)
            .WithMaxLineLength(39)
            .VerifyAsync(
                """
                [assembly:	System.CLSCompliant(true)]
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 38,
        IndentSize = 3
    )]
    [Skip("Deferred pending shared tab-width coverage consolidation: https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261")]
    public Task Fix_inline_tab_one_above_configured_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(3)
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                ↓[assembly:	System.CLSCompliant(true)]↑
                """,
                """
                [assembly:
                   System.CLSCompliant(true)
                ]
                """
            );
}

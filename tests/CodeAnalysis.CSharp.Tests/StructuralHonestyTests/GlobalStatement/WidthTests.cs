using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.GlobalStatement;

public class WidthTests
{
    // The settled root call is 30 characters; authored indentation must not consume its width budget.
    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Below,
        Items = ItemCount.Single,
        MaxLineLength = 31
    )]
    public Task Fix_root_baseline_leaves_child_one_below_limit_without_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .WithMaxLineLength(31)
            .VerifyAsync(
                """
                    ↓System.Console.WriteLine(123);↑
                """,
                """
                System.Console.WriteLine(123);
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.At,
        Items = ItemCount.Single,
        MaxLineLength = 30
    )]
    public Task Fix_root_baseline_leaves_child_exactly_at_limit_without_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                    ↓System.Console.WriteLine(123);↑
                """,
                """
                System.Console.WriteLine(123);
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Single,
        MaxLineLength = 29
    )]
    public Task Fix_child_one_above_limit_expands_after_root_baseline_is_resolved() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                    ↓System.Console.WriteLine(123);↑
                """,
                """
                System.Console.WriteLine(
                    123
                );
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        Items = ItemCount.Single,
        MaxLineLength = 25
    )]
    public Task No_diagnostic_for_exhausted_child_width_without_wrapper_reductions() =>
        StructuralHonestyAnalyzer.CreateTest()
            .AsConsoleApplication()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                System.Console.WriteLine(
                    "This literal is unavoidably longer than the configured limit."
                );
                """
            );
}

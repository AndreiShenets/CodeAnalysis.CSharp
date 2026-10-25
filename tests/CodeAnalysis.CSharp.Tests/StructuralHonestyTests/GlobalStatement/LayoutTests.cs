using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.GlobalStatement;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(GlobalStatementSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_root_declarations_expressions_and_control_flow_at_level_zero() =>
        StructuralHonestyAnalyzer.CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                int value = 1;
                System.Console.WriteLine(value);
                if (value > 0) System.Console.WriteLine(value);
                """
            );

    [Test]
    [TestArea(
        typeof(GlobalStatementSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Below,
        Items = ItemCount.Multiple
    )]
    public Task Fix_root_owner_places_wrapped_entries_without_rewriting_statement_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                    ↓int value = 1; System.Console.WriteLine(value); if (value > 0) System.Console.WriteLine(value);↑
                """,
                """
                int value = 1;
                System.Console.WriteLine(value);
                if (value > 0) System.Console.WriteLine(value);
                """
            );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(GlobalStatementSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public Task Fix_root_and_nested_block_owners_compose_in_one_fix_without_a_wrapper_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                    ↓{ { System.Console.WriteLine("nested"); } }↑
                """,
                """
                {
                    {
                        System.Console.WriteLine("nested");
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public Task Fix_supported_list_beneath_preserved_if_interior_uses_structural_not_authored_indent() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                ↓if (true)
                      System.Console.WriteLine(
                1);↑
                """,
                """
                if (true)
                      System.Console.WriteLine(
                        1
                    );
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.GlobalStatement;

public class ConfigurationTests
{
    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(GlobalStatementSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Below,
        Items = ItemCount.Single,
        IndentStyle = Indentation.Tab,
        IndentSize = 3
    )]
    public Task Fix_tab_indentation_adds_only_nested_block_levels() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                	↓{ { System.Console.WriteLine(1); } }↑
                """,
                """
                {
                	{
                		System.Console.WriteLine(1);
                	}
                }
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
        Items = ItemCount.Single,
        IndentSize = 2
    )]
    public Task Fix_custom_indent_size_keeps_root_at_zero_and_nested_entries_one_level_apart() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                      ↓{ { System.Console.WriteLine(1); } }↑
                """,
                """
                {
                  {
                    System.Console.WriteLine(1);
                  }
                }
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
        Items = ItemCount.Single,
        EndOfLine = LineEnding.Lf
    )]
    public Task Fix_lf_child_boundaries_preserves_existing_crlf_final_newline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "    ↓{ System.Console.WriteLine(1); }\r\n↑",
                "{\n    System.Console.WriteLine(1);\n}\r\n"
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
        Items = ItemCount.Single,
        EndOfLine = LineEnding.CrLf
    )]
    public Task Fix_crlf_child_boundaries_preserves_absent_final_newline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "    ↓{ System.Console.WriteLine(1); }↑",
                "{\r\n    System.Console.WriteLine(1);\r\n}"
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
        Items = ItemCount.Single,
        EndOfLine = LineEnding.Cr
    )]
    public Task Fix_cr_child_boundaries_preserves_existing_lf_final_newline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "    ↓{ System.Console.WriteLine(1); }\n↑",
                "{\r    System.Console.WriteLine(1);\r}\n"
            );
}

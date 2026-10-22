using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ArgumentList;

[Skip("All current test classes are temporarily skipped.")]
public class AllHostConfigurationTests
{
    [Test]
    public Task No_diagnostic_for_invocation_full_line_one_below_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .AsConsoleApplication()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                System.Console.WriteLine("😀");
                """
            );

    [Test]
    public Task No_diagnostic_for_invocation_full_line_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .AsConsoleApplication()
            .WithMaxLineLength(31)
            .VerifyAsync(
                """
                System.Console.WriteLine("😀");
                """
            );

    [Test]
    public Task Fix_invocation_full_line_one_above_width_limit_counts_utf16() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓System.Console.WriteLine("😀");↑
                """,
                """
                System.Console.WriteLine(
                    "😀"
                );
                """
            );

    [Test]
    public Task Fix_invocation_tab_literal_width_uses_custom_size_and_tab_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(33)
            .VerifyAsync(
                """
                ↓System.Console.WriteLine("a	b");↑
                """,
                """
                System.Console.WriteLine(
                	"a	b"
                );
                """
            );

    [Test]
    public Task Fix_creation_expands_for_unavoidable_exterior_prefix_and_suffix_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓class C
                {
                    object extraordinarilyLongFieldName = new System.Tuple<int>(1); // retained overlong suffix
                }↑
                """,
                """
                class C
                {
                    object extraordinarilyLongFieldName = new System.Tuple<int>(
                        1
                    ); // retained overlong suffix
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_empty_creation_list_under_width_pressure() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    object extraordinarilyLongFieldName = new object();
                }
                """
            );

    [Test]
    public Task Fix_empty_invocation_list_preserves_shape_and_removes_comment_adjacent_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                ↓System.Console.WriteLine(

                    // reserved

                   );↑
                """,
                """
                System.Console.WriteLine(
                // reserved
                );
                """
            );

    [Test]
    public Task Fix_invocation_directives_preserve_crlf_and_disabled_text_under_configured_lf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "↓System.Console.WriteLine(\r\n\r\n #if FIRST \r\n\r\n  1\r\n #else\r\n    2 /* disabled */\r\n #endif\r\n\r\n );↑",
                "System.Console.WriteLine(\n #if FIRST \r\n    1\n #else\r\n    2 /* disabled */\r\n #endif\r\n);"
            );

    [Test]
    public Task Fix_invocation_directives_preserve_disabled_first_branch_under_configured_lf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓System.Console.WriteLine(\r\n\r\n #if FIRST \r\n\r\n  1\r\n #else\r\n    2 /* disabled */\r\n #endif\r\n\r\n );↑",
                "System.Console.WriteLine(\n #if FIRST \r\n\r\n  1\r\n #else\r\n    2 /* disabled */\n #endif\r\n);"
            );
}

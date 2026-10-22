using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.AttributeList;

[Skip("All current test classes are temporarily skipped.")]
public class ConfigurationTests
{
    [Test]
    public Task Fix_two_space_detached_target_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class C
                {
                  [
                return: System.Diagnostics.CodeAnalysis.MaybeNull
                ]
                  string M() => "";
                }↑
                """,
                """
                class C
                {
                  [
                    return:
                      System.Diagnostics.CodeAnalysis.MaybeNull
                  ]
                  string M() => "";
                }
                """
            );

    [Test]
    public Task Fix_tab_indentation_distinguishes_equal_width_spaces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓[
                   System.CLSCompliant(true)

                   ,

                   System.Serializable
                ]
                class C { }↑
                """,
                """
                [
                	System.CLSCompliant(true)

                	,

                	System.Serializable
                ]
                class C { }
                """
            );

    [Test]
    public Task Fix_space_style_replaces_entry_tabs() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[
                	System.Serializable
                ]
                class C { }↑
                """,
                """
                [
                    System.Serializable
                ]
                class C { }
                """
            );

    [Test]
    public Task Fix_explicit_lf_changes_only_owned_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓[assembly: System.Reflection.AssemblyTitle(\r\n  \"title\")\r]↑",
                "[assembly:\n    System.Reflection.AssemblyTitle(\r\n  \"title\")\n]"
            );

    [Test]
    public Task Fix_explicit_crlf_changes_existing_and_introduced_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓[assembly: System.CLSCompliant(true)\n]↑",
                "[assembly:\r\n    System.CLSCompliant(true)\r\n]"
            );

    [Test]
    public Task Fix_explicit_cr_changes_existing_and_introduced_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓[assembly: System.CLSCompliant(true)\r\n]↑",
                "[assembly:\r    System.CLSCompliant(true)\r]"
            );

    [Test]
    public Task Fix_infers_crlf_for_new_breaks_without_final_newline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓[assembly: System.CLSCompliant(true)\r\n]↑",
                "[assembly:\r\n    System.CLSCompliant(true)\r\n]"
            );

    [Test]
    public Task Fix_infers_cr_for_new_breaks_without_final_newline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓[assembly: System.CLSCompliant(true)\r]↑",
                "[assembly:\r    System.CLSCompliant(true)\r]"
            );

    [Test]
    public Task Fix_invalid_eol_setting_preserves_existing_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "// first\r\n↓[assembly: System.CLSCompliant(true)\n]↑",
                "// first\r\n[assembly:\r\n    System.CLSCompliant(true)\n]"
            );

    [Test]
    public Task Fix_directive_terminating_endings_remain_exact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓[assembly:\r\n\r\n  #region Attributes  \r\n\r\nSystem.CLSCompliant(true)\r\n\r\n  #endregion  \r\n\r\n]↑",
                "[assembly:\n  #region Attributes  \r\n    System.CLSCompliant(true)\n  #endregion  \r\n]"
            );

    [Test]
    public Task No_diagnostic_for_internal_line_one_below_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                [assembly: System.CLSCompliant(true)]
                """
            );

    [Test]
    public Task No_diagnostic_for_internal_line_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(37)
            .VerifyAsync(
                """
                [assembly: System.CLSCompliant(true)]
                """
            );

    [Test]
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

    [Test]
    public Task Fix_comment_style_with_zero_visual_delta_preserves_interior_bytes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓[
                   /* first
                  irregular
                	 interior */
                	System.Serializable
                ]
                class C { }↑
                """,
                """
                [
                	/* first
                  irregular
                	 interior */
                	System.Serializable
                ]
                class C { }
                """
            );

    [Test]
    public Task Fix_tab_comment_delta_preserves_space_remainder() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓[
                 /* first
                	 text
                  end */ System.Serializable
                ]
                class C { }↑
                """,
                """
                [
                	/* first
                		text
                	 end */
                	System.Serializable
                ]
                class C { }
                """
            );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.InterfaceDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class ConfigurationTests
{
    [Test]
    public Task Fix_nested_section_starts_use_custom_two_space_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class Outer
                {
                  interface I<T, U>
                where T : class
                      where U : class
                  { }
                }↑
                """,
                """
                class Outer
                {
                  interface I<T, U>
                    where T : class
                    where U : class
                  { }
                }
                """
            );

    [Test]
    public Task Fix_tab_style_replaces_equal_visual_width_spaces_at_both_starts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓class Outer
                {
                	interface I<T, U>
                      where T : class
                      where U : class
                	{ }
                }↑
                """,
                """
                class Outer
                {
                	interface I<T, U>
                		where T : class
                		where U : class
                	{ }
                }
                """
            );

    [Test]
    public Task Fix_space_style_replaces_tabs_at_both_section_starts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T, U>
                	where T : class
                	where U : class
                { }↑
                """,
                """
                interface I<T, U>
                    where T : class
                    where U : class
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_custom_tab_indentation_at_both_starts() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                interface I<T, U>
                	where T : class
                	where U : class
                { }
                """
            );

    [Test]
    public Task Fix_tab_comment_deltas_keep_remainders_and_nonleading_tabs_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓interface I<T, U>
                 /* header
                	 text	content
                  end */ where T : class
                 /* sibling
                	 text	content
                  end */ where U : class
                { }↑
                """,
                """
                interface I<T, U>
                	/* header
                		text	content
                	 end */
                	where T : class
                	/* sibling
                		text	content
                	 end */
                	where U : class
                { }
                """
            );

    [Test]
    public Task Fix_comment_style_with_zero_visual_delta_preserves_interiors_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓interface I<T, U>
                   /* header
                  irregular
                	 text */
                	where T : class
                   /* sibling
                 irregular
                	 text */
                	where U : class
                { }↑
                """,
                """
                interface I<T, U>
                	/* header
                  irregular
                	 text */
                	where T : class
                	/* sibling
                 irregular
                	 text */
                	where U : class
                { }
                """
            );

    [Test]
    public Task Fix_configured_lf_normalizes_existing_and_introduced_section_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓interface I<T, U> where T : class\r\n    where U : class\r{ }↑",
                "interface I<T, U>\n    where T : class\n    where U : class\r{ }"
            );

    [Test]
    public Task Fix_configured_crlf_normalizes_canonical_section_start_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓interface I<T, U>\n    where T : class\n    where U : class\n{ }↑",
                "interface I<T, U>\r\n    where T : class\r\n    where U : class\n{ }"
            );

    [Test]
    public Task Fix_configured_cr_normalizes_existing_and_introduced_section_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓interface I<T, U> where T : class\n    where U : class\r\n{ }↑",
                "interface I<T, U>\r    where T : class\r    where U : class\r\n{ }"
            );

    [Test]
    public Task Fix_infers_lf_for_new_section_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓interface I<T, U> where T : class\nwhere U : class\n{ }↑",
                "interface I<T, U>\n    where T : class\n    where U : class\n{ }"
            );

    [Test]
    public Task Fix_infers_crlf_for_new_section_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓interface I<T, U> where T : class\r\nwhere U : class\r\n{ }↑",
                "interface I<T, U>\r\n    where T : class\r\n    where U : class\r\n{ }"
            );

    [Test]
    public Task Fix_infers_cr_for_new_section_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓interface I<T, U> where T : class\rwhere U : class\r{ }↑",
                "interface I<T, U>\r    where T : class\r    where U : class\r{ }"
            );

    [Test]
    public Task Fix_invalid_eol_setting_infers_first_ending_and_preserves_existing_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "// first\r\n↓interface I<T, U> where T : class\nwhere U : class\r{ }↑",
                "// first\r\ninterface I<T, U>\r\n    where T : class\n    where U : class\r{ }"
            );

    [Test]
    public Task Fix_configured_eol_keeps_mixed_directive_terminators_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓interface I<T, U>\r\n\r\n #region Header  \r\n\r\nwhere T : class\r\n\r\n  #pragma warning disable CS0618  \r\rwhere U : class\r\n #endregion  \n{ }↑",
                "interface I<T, U>\n #region Header  \r\n    where T : class\n  #pragma warning disable CS0618  \r    where U : class\r\n #endregion  \n{ }"
            );

    [Test]
    public Task Fix_configured_eol_keeps_mixed_comment_interiors_and_internal_whitespace_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓interface I<T, U>\r\n/* header\r text\n \t\r\n end */ where T : class\r\n/* sibling\n text\r \t\r\n end */ where U : class\r\n{ }↑",
                "interface I<T, U>\n    /* header\r     text\n \t\r\n     end */\n    where T : class\n    /* sibling\n     text\r \t\r\n     end */\n    where U : class\r\n{ }"
            );
}

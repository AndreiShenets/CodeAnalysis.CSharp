using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ClassDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class ConfigurationTests
{
    [Test]
    public Task Fix_nested_section_and_clause_interiors_use_two_space_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class Outer
                {
                  class C<T, U>
                where T : class,
                new() where U : class,
                new()
                  { }
                }↑
                """,
                """
                class Outer
                {
                  class C<T, U>
                    where T
                      : class,
                      new()
                    where U
                      : class,
                      new()
                  { }
                }
                """
            );

    [Test]
    public Task Fix_tab_style_replaces_equal_visual_width_spaces_at_both_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓class Outer
                {
                	class C<T, U>
                      where T : class
                      where U : class
                	{ }
                }↑
                """,
                """
                class Outer
                {
                	class C<T, U>
                		where T : class
                		where U : class
                	{ }
                }
                """
            );

    [Test]
    public Task Fix_space_style_replaces_tabs_at_both_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>
                	where T : class
                	where U : class
                { }↑
                """,
                """
                class C<T, U>
                    where T : class
                    where U : class
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_nested_tab_section_and_clause_continuations() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                class Outer
                {
                	class C<T, U>
                		where T
                			: class,
                			new()
                		where U : class
                	{ }
                }
                """
            );

    [Test]
    public Task Fix_tab_section_comments_use_clause_baseline_without_changing_zero_delta_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓class C<T, U>
                   /* first
                 exact */
                   where T : class
                   /* sibling
                	 exact */
                   where U : class
                { }↑
                """,
                """
                class C<T, U>
                	/* first
                 exact */
                	where T : class
                	/* sibling
                	 exact */
                	where U : class
                { }
                """
            );

    [Test]
    public Task Fix_explicit_lf_normalizes_existing_and_introduced_section_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C<T, U> where T : class\r\n    where U : class\r{ }↑",
                "class C<T, U>\n    where T : class\n    where U : class\r{ }"
            );

    [Test]
    public Task Fix_explicit_crlf_normalizes_existing_and_introduced_section_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓class C<T, U> where T : class\n    where U : class\r{ }↑",
                "class C<T, U>\r\n    where T : class\r\n    where U : class\r{ }"
            );

    [Test]
    public Task Fix_explicit_cr_normalizes_existing_and_introduced_section_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓class C<T, U> where T : class\r\n    where U : class\n{ }↑",
                "class C<T, U>\r    where T : class\r    where U : class\n{ }"
            );

    [Test]
    public Task Fix_infers_lf_for_introduced_section_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓class C<T, U> where T : class\nwhere U : class\n{ }↑",
                "class C<T, U>\n    where T : class\n    where U : class\n{ }"
            );

    [Test]
    public Task Fix_infers_crlf_for_introduced_section_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓class C<T, U> where T : class\r\nwhere U : class\r\n{ }↑",
                "class C<T, U>\r\n    where T : class\r\n    where U : class\r\n{ }"
            );

    [Test]
    public Task Fix_infers_cr_for_introduced_section_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓class C<T, U> where T : class\rwhere U : class\r{ }↑",
                "class C<T, U>\r    where T : class\r    where U : class\r{ }"
            );

    [Test]
    public Task Fix_invalid_eol_setting_infers_first_source_ending_for_new_breaks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "// first\r\n↓class C<T, U> where T : class\nwhere U : class\r{ }↑",
                "// first\r\nclass C<T, U>\r\n    where T : class\n    where U : class\r{ }"
            );

    [Test]
    public Task No_diagnostic_for_configured_lf_section_preserves_exterior_cr() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("lf")
            .VerifyAsync("class C<T, U>\n    where T : class\n    where U : class\r{ }");

    [Test]
    public Task No_diagnostic_for_configured_crlf_section_preserves_exterior_lf() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("crlf")
            .VerifyAsync("class C<T, U>\r\n    where T : class\r\n    where U : class\n{ }");

    [Test]
    public Task No_diagnostic_for_configured_cr_section_preserves_exterior_crlf() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("cr")
            .VerifyAsync("class C<T, U>\r    where T : class\r    where U : class\r\n{ }");

    [Test]
    public Task Fix_lf_configuration_preserves_crlf_and_cr_directive_endings_at_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C<T, U>\r\n\r\n #region Constraints  \r\n\r\nwhere T : class\r\n\r\n  #endregion  \r\rwhere U : class\r\n{ }↑",
                "class C<T, U>\n #region Constraints  \r\n    where T : class\n  #endregion  \r    where U : class\r\n{ }"
            );

    [Test]
    public Task Fix_crlf_configuration_preserves_lf_and_cr_directive_endings_at_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓class C<T, U>\n\n #region Constraints  \n\nwhere T : class\n\n  #endregion  \r\rwhere U : class\n{ }↑",
                "class C<T, U>\r\n #region Constraints  \n    where T : class\r\n  #endregion  \r    where U : class\n{ }"
            );

    [Test]
    public Task Fix_cr_configuration_preserves_lf_and_crlf_directive_endings_at_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓class C<T, U>\n\n #region Constraints  \n\nwhere T : class\n\n  #endregion  \r\n\r\nwhere U : class\n{ }↑",
                "class C<T, U>\r #region Constraints  \n    where T : class\r  #endregion  \r\n    where U : class\n{ }"
            );

    [Test]
    public Task Fix_configured_section_endings_preserve_trailing_comment_interiors_and_final_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C<T, U> /* header\r exact */ where T : class /* sibling\r\n  exact */ where U : class /* exterior\r exact */\r\n\r\n{ }↑",
                "class C<T, U> /* header\r exact */\n    where T : class /* sibling\r\n  exact */\n    where U : class /* exterior\r exact */\r\n\r\n{ }"
            );
}

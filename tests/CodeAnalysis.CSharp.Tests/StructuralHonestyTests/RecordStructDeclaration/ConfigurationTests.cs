using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RecordStructDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class ConfigurationTests
{
    [Test]
    public Task Fix_tab_style_replaces_equal_visual_spaces_without_shifting_comment_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("TaB")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓record struct R<T, U>
                   /* header
                 irregular
                	 bytes */
                   where T : class
                   /* sibling
                	 irregular
                 bytes */
                   where U : class;↑
                """,
                """
                record struct R<T, U>
                	/* header
                 irregular
                	 bytes */
                	where T : class
                	/* sibling
                	 irregular
                 bytes */
                	where U : class;
                """
            );

    [Test]
    public Task Fix_custom_space_style_replaces_actual_tabs_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓record struct R<T, U>
                	where T : class
                	where U : class;↑
                """,
                """
                record struct R<T, U>
                  where T : class
                  where U : class;
                """
            );

    [Test]
    public Task Fix_custom_tab_style_shifts_comment_remainders_and_keeps_nonleading_tabs() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓record struct R<T, U>
                 /* header
                	 text	content
                  end */ where T : class
                 /* sibling
                	 text	content
                  end */ where U : class;↑
                """,
                """
                record struct R<T, U>
                	/* header
                		text	content
                	 end */
                	where T : class
                	/* sibling
                		text	content
                	 end */
                	where U : class;
                """
            );

    [Test]
    public Task Fix_nested_continued_name_uses_structural_baseline_with_custom_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class Outer
                {
                  public record struct
                    R<T, U> where T : class where U : class;
                }↑
                """,
                """
                class Outer
                {
                  public record struct
                    R<T, U>
                      where T : class
                      where U : class;
                }
                """
            );

    [Test]
    public Task Fix_configured_lf_normalizes_existing_and_introduced_section_breaks_only() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓record struct R<T, U>\r\n    where T : class where U : class\r\n\r\n  ;↑",
                "record struct R<T, U>\n    where T : class\n    where U : class\r\n\r\n  ;"
            );

    [Test]
    public Task Fix_configured_crlf_normalizes_existing_and_introduced_section_breaks_only() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓record struct R<T, U> where T : class\n    where U : class\n\n  ;↑",
                "record struct R<T, U>\r\n    where T : class\r\n    where U : class\n\n  ;"
            );

    [Test]
    public Task Fix_configured_cr_normalizes_existing_and_introduced_section_breaks_only() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓record struct R<T, U>\n    where T : class where U : class\r\n\r\n  ;↑",
                "record struct R<T, U>\r    where T : class\r    where U : class\r\n\r\n  ;"
            );

    [Test]
    public Task Fix_inferred_crlf_is_used_for_new_section_breaks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓record struct R<T, U>\r\nwhere T : class where U : class;↑",
                "record struct R<T, U>\r\n    where T : class\r\n    where U : class;"
            );

    [Test]
    public Task Fix_invalid_eol_setting_infers_first_cr_ending_for_new_breaks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "↓record struct R<T, U>\rwhere T : class where U : class\n\n  ;↑",
                "record struct R<T, U>\r    where T : class\r    where U : class\n\n  ;"
            );

    [Test]
    public Task Fix_missing_eol_setting_without_existing_breaks_defaults_to_lf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓record struct R<T, U, V> where T : class where U : class where V : class;↑",
                "record struct R<T, U, V>\n    where T : class\n    where U : class\n    where V : class;"
            );
}

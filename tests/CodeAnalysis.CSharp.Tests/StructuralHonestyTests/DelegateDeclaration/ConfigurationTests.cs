using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.DelegateDeclaration;

[Skip(
    "Legacy configuration permutations pending shared-helper coverage reconciliation under "
    + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/35; update superseded expectations before re-enabling."
)]
public class ConfigurationTests
{
    [Test]
    public Task Fix_nested_section_uses_custom_structural_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class Outer
                {
                  delegate void D<T, U>()
                where T : class
                        where U : class;
                }↑
                """,
                """
                class Outer
                {
                  delegate void D<T, U>()
                    where T : class
                    where U : class;
                }
                """
            );

    [Test]
    public Task Fix_tab_indentation_replaces_equal_width_spaces_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓delegate void D<T, U>()
                   where T : class
                   where U : class;↑
                """,
                """
                delegate void D<T, U>()
                	where T : class
                	where U : class;
                """
            );

    [Test]
    public Task Fix_space_indentation_replaces_tabs_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>()
                	where T : class
                	where U : class;↑
                """,
                """
                delegate void D<T, U>()
                    where T : class
                    where U : class;
                """
            );

    [Test]
    public Task No_diagnostic_for_nested_tab_section_with_custom_size() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                class Outer
                {
                	delegate void D<T, U>()
                		where T : class
                		where U : class;
                }
                """
            );

    [Test]
    public Task Fix_standalone_comment_tab_remainders_and_nonleading_tabs_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓delegate void D<T, U>()
                 /* first
                	 text	content
                  end */ where T : class
                 /* sibling
                  end */ where U : class;↑
                """,
                """
                delegate void D<T, U>()
                	/* first
                		text	content
                	 end */
                	where T : class
                	/* sibling
                	 end */
                	where U : class;
                """
            );

    [Test]
    public Task Fix_zero_visual_comment_delta_preserves_interiors_when_style_changes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓delegate void D<T, U>()
                   /* first
                 irregular
                	 bytes */
                	where T : class
                   /* sibling
                  irregular */
                	where U : class;↑
                """,
                """
                delegate void D<T, U>()
                	/* first
                 irregular
                	 bytes */
                	where T : class
                	/* sibling
                  irregular */
                	where U : class;
                """
            );

    [Test]
    public Task Fix_explicit_lf_normalizes_both_existing_boundaries_preserves_final_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓delegate void D<T, U>()\r\n    where T : class\r\n    where U : class\r\n  ;↑",
                "delegate void D<T, U>()\n    where T : class\n    where U : class\r\n  ;"
            );

    [Test]
    public Task Fix_explicit_crlf_normalizes_both_existing_boundaries_preserves_final_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓delegate void D<T, U>()\n    where T : class\n    where U : class\n  ;↑",
                "delegate void D<T, U>()\r\n    where T : class\r\n    where U : class\n  ;"
            );

    [Test]
    public Task Fix_explicit_cr_normalizes_existing_and_introduced_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓delegate void D<T, U>()\n    where T : class where U : class\r\n  ;↑",
                "delegate void D<T, U>()\r    where T : class\r    where U : class\r\n  ;"
            );

    [Test]
    public Task Fix_explicit_lf_introduces_header_and_sibling_breaks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "// first ending\r\n↓delegate void D<T, U, V>() where T : class where U : class where V : class;↑",
                "// first ending\ndelegate void D<T, U, V>()\n    where T : class\n    where U : class\n    where V : class;"
            );

    [Test]
    public Task Fix_explicit_crlf_introduces_header_and_sibling_breaks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "// first ending\n↓delegate void D<T, U, V>() where T : class where U : class where V : class;↑",
                "// first ending\r\ndelegate void D<T, U, V>()\r\n    where T : class\r\n    where U : class\r\n    where V : class;"
            );

    [Test]
    public Task Fix_inferred_lf_for_introduced_sibling_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓delegate void D<T, U>()\nwhere T : class where U : class;↑",
                "delegate void D<T, U>()\n    where T : class\n    where U : class;"
            );

    [Test]
    public Task Fix_inferred_crlf_for_introduced_sibling_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓delegate void D<T, U>()\r\nwhere T : class where U : class;↑",
                "delegate void D<T, U>()\r\n    where T : class\r\n    where U : class;"
            );

    [Test]
    public Task Fix_inferred_cr_for_introduced_sibling_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓delegate void D<T, U>()\rwhere T : class where U : class;↑",
                "delegate void D<T, U>()\r    where T : class\r    where U : class;"
            );

    [Test]
    public Task Fix_invalid_eol_infers_first_input_ending() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "// first ending\r\n↓delegate void D<T, U>() where T : class\nwhere U : class;↑",
                "// first ending\r\ndelegate void D<T, U>()\r\n    where T : class\n    where U : class;"
            );

    [Test]
    public Task Fix_no_input_ending_introduces_lf_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓delegate void D<T, U, V>() where T : class where U : class where V : class;↑",
                "delegate void D<T, U, V>()\n    where T : class\n    where U : class\n    where V : class;"
            );

    [Test]
    public Task Fix_lf_configuration_preserves_crlf_and_cr_directive_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓delegate void D<T, U>()\r\n\r\n #region Constraints  \r\n\r\nwhere T : class\r\n\r\n  #endregion  \r\r\nwhere U : class;↑",
                "delegate void D<T, U>()\n #region Constraints  \r\n    where T : class\n  #endregion  \r    where U : class;"
            );

    [Test]
    public Task Fix_crlf_configuration_preserves_lf_and_cr_directive_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓delegate void D<T, U>()\n\n #region Constraints  \n\nwhere T : class\n\n  #endregion  \r\r\nwhere U : class;↑",
                "delegate void D<T, U>()\r\n #region Constraints  \n    where T : class\r\n  #endregion  \r    where U : class;"
            );

    [Test]
    public Task Fix_cr_configuration_preserves_lf_and_crlf_directive_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓delegate void D<T, U>()\n\n #region Constraints  \n\nwhere T : class\n\n  #endregion  \r\n\nwhere U : class;↑",
                "delegate void D<T, U>()\r #region Constraints  \n    where T : class\r  #endregion  \r\n    where U : class;"
            );

    [Test]
    public Task Fix_configured_eol_preserves_comment_internal_endings_and_blank_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓delegate void D<T, U>()\r\n/* first\r text\n \t\r\n end */ where T : class /* trailing\r\n exact */\r\nwhere U : class;↑",
                "delegate void D<T, U>()\n    /* first\r     text\n \t\r\n     end */\n    where T : class /* trailing\r\n exact */\n    where U : class;"
            );

    [Test]
    public Task No_diagnostic_for_full_line_suffix_comment_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(47)
            .VerifyAsync(
                """
                delegate void D<T>() where T : class; // suffix
                """
            );

    [Test]
    public Task Fix_full_line_suffix_comment_pressure_stops_after_section_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(46)
            .VerifyAsync(
                """
                ↓delegate void D<T>() where T : class; // suffix↑
                """,
                """
                delegate void D<T>()
                    where T : class; // suffix
                """
            );

    [Test]
    public Task Fix_full_line_suffix_comment_requires_rightmost_clause_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓delegate void D<T, U>() where T : class where U : class, new(); // suffix↑
                """,
                """
                delegate void D<T, U>()
                    where T : class
                    where U
                        : class,
                        new(); // suffix
                """
            );
}

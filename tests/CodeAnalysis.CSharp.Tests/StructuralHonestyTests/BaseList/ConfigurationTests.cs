using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.BaseList;

[Skip("All current test classes are temporarily skipped.")]
public class ConfigurationTests
{
    [Test]
    public Task No_diagnostic_for_pair_one_below_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(22)
            .VerifyAsync(
                """
                interface IFirst { }
                interface ISecond { }
                class C
                    : IFirst, ISecond
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_pair_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(21)
            .VerifyAsync(
                """
                interface IFirst { }
                interface ISecond { }
                class C
                    : IFirst, ISecond
                { }
                """
            );

    [Test]
    public Task Fix_pair_one_above_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                class C
                    : IFirst, ISecond
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                class C
                    : IFirst,
                    ISecond
                { }
                """
            );

    [Test]
    public Task Fix_entry_indentation_before_width_avoids_unnecessary_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(21)
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                class C
                    :
                                        IFirst, ISecond
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                class C
                    : IFirst, ISecond
                { }
                """
            );

    [Test]
    public Task Fix_two_space_entry_and_standalone_comma_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                struct S :
                IFirst
                    , ISecond
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                struct S :
                  IFirst
                  ,
                  ISecond
                { }
                """
            );

    [Test]
    public Task Fix_tab_style_replaces_equal_width_spaces_at_owned_starts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                struct S :
                   IFirst
                   , ISecond
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                struct S :
                	IFirst
                	,
                	ISecond
                { }
                """
            );

    [Test]
    public Task Fix_space_style_replaces_tabs_at_owned_starts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                class C :
                	IFirst,
                	ISecond
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                class C :
                    IFirst,
                    ISecond
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_case_insensitive_tabs_and_default_tab_width_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("TaB")
            .WithMaxLineLength(21)
            .VerifyAsync(
                """
                interface IFirst { }
                interface ISecond { }
                class C
                	: IFirst, ISecond
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_nondefault_tab_width_and_inline_tab_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(22)
            .VerifyAsync(
                """
                interface IFirst { }
                interface ISecond { }
                class C
                	: IFirst,	ISecond
                { }
                """
            );

    [Test]
    public Task Fix_nondefault_tab_width_and_inline_tab_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(21)
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                class C
                	: IFirst,	ISecond
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                class C
                	: IFirst,
                	ISecond
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_utf16_suffix_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                interface IFirst { }
                interface ISecond { }
                class C
                    : IFirst, ISecond /* 😀 */
                { }
                """
            );

    [Test]
    public Task Fix_utf16_suffix_one_above_limit_preserves_final_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                ↓interface IFirst { }
                interface ISecond { }
                class C
                    : IFirst, ISecond /* 😀 */
                { }↑
                """,
                """
                interface IFirst { }
                interface ISecond { }
                class C
                    : IFirst,
                    ISecond /* 😀 */
                { }
                """
            );

    [Test]
    public Task Fix_invalid_indent_style_uses_spaces_with_custom_size() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("invalid")
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓enum E :
                byte
                { Value }↑
                """,
                """
                enum E :
                  byte
                { Value }
                """
            );

    [Test]
    public Task Fix_explicit_lf_only_at_owned_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓interface IA { }\r\ninterface IB { }\r\nclass C\r\n    : IA,\r\nIB\r\n{ }↑",
                "interface IA { }\ninterface IB { }\nclass C\r\n    : IA,\n    IB\r\n{ }"
            );

    [Test]
    public Task Diagnostic_for_configured_eol_mismatch_in_otherwise_canonical_list() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓interface IA { }\ninterface IB { }\nclass C\n    : IA,\r\n    IB\n{ }↑"
            );

    [Test]
    public Task Fix_only_configured_eol_mismatch_in_otherwise_canonical_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓interface IA { }\ninterface IB { }\nclass C\n    : IA,\r\n    IB\n{ }↑",
                "interface IA { }\ninterface IB { }\nclass C\n    : IA,\n    IB\n{ }"
            );

    [Test]
    public Task No_diagnostic_for_configured_owned_endings_and_different_exterior_endings() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "interface IA { }\ninterface IB { }\nclass C\r\n    : IA,\n    IB\r\n{ }"
            );

    [Test]
    public Task Fix_explicit_crlf_existing_and_introduced_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓interface IA { }\ninterface IB { }\ninterface IC { }\nclass C\n    : IA, IB,\nIC\n{ }↑",
                "interface IA { }\r\ninterface IB { }\r\ninterface IC { }\r\nclass C\n    : IA,\r\n    IB,\r\n    IC\n{ }"
            );

    [Test]
    public Task Fix_explicit_cr_existing_and_introduced_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓interface IA { }\ninterface IB { }\nclass C :\nIA, IB\n{ }↑",
                "interface IA { }\rinterface IB { }\rclass C :\r    IA,\r    IB\n{ }"
            );

    [Test]
    public Task Fix_inferred_crlf_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓interface IA { }\r\ninterface IB { }\r\nclass C : IA,\r\nIB\r\n{ }↑",
                "interface IA { }\r\ninterface IB { }\r\nclass C : IA,\r\n    IB\r\n{ }"
            );

    [Test]
    public Task Fix_invalid_eol_setting_infers_cr_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "↓interface IA { }\rinterface IB { }\rclass C : IA,\rIB\r{ }↑",
                "interface IA { }\rinterface IB { }\rclass C : IA,\r    IB\r{ }"
            );

    [Test]
    public Task Fix_without_existing_line_ending_introduces_lf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓interface IA { } interface IB { } interface IC { } class C : IA, IB, IC { }↑",
                "interface IA { }\ninterface IB { }\ninterface IC { }\nclass C : IA,\n    IB,\n    IC { }"
            );

    [Test]
    public Task Fix_standalone_comment_tabs_space_remainders_and_nonleading_tab() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓interface IFirst { }
                struct S
                	:
                 /* guard
                	 text	content
                  end */ IFirst
                { }↑
                """,
                """
                interface IFirst { }
                struct S
                	:
                	/* guard
                		text	content
                	 end */
                	IFirst
                { }
                """
            );

    [Test]
    public Task Fix_zero_visual_comment_delta_changes_only_exterior_style() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓interface IFirst { }
                class C
                	:
                   /* guard
                 irregular
                	 bytes */
                	IFirst
                { }↑
                """,
                """
                interface IFirst { }
                class C
                	:
                	/* guard
                 irregular
                	 bytes */
                	IFirst
                { }
                """
            );

    [Test]
    public Task Fix_comment_shift_preserves_mixed_internal_eols_and_blank_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓interface IFirst { }\nclass C\n    :\r\n/* first\r\n  detail\r\n \t\r\n\n last\rend */ IFirst\r\n{ }↑",
                "interface IFirst { }\nclass C\n    :\n    /* first\r\n      detail\r\n \t\r\n\n     last\r    end */\n    IFirst\r\n{ }"
            );
}

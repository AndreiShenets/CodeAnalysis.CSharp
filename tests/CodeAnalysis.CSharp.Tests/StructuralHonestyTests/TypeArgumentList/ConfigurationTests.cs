using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;

public class ConfigurationTests
{
    [Test]
    public Task No_diagnostic_for_line_one_below_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(37)
            .VerifyAsync(
                """
                class C
                {
                    System.Tuple<int, string> value;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_line_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                class C
                {
                    System.Tuple<int, string> value;
                }
                """
            );

    [Test]
    public Task Fix_line_one_above_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<int, string> value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<
                        int,
                        string
                    > value;
                }
                """
            );

    [Test]
    public Task Fix_full_line_prefix_pressure_preserves_field_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                ↓class C
                {
                    public System.Tuple<int, string> value;
                }↑
                """,
                """
                class C
                {
                    public System.Tuple<
                        int,
                        string
                    > value;
                }
                """
            );

    [Test]
    public Task Fix_full_line_suffix_pressure_through_unformatted_field() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓using System.Collections.Generic;

                class C
                {
                    Dictionary<int, string> descriptiveFieldName;
                }↑
                """,
                """
                using System.Collections.Generic;

                class C
                {
                    Dictionary<
                        int,
                        string
                    > descriptiveFieldName;
                }
                """
            );
    [Test]
    public Task No_diagnostic_for_default_tab_width_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                class C
                {
                	System.Tuple<int, string> value;
                }
                """
            );

    [Test]
    public Task Fix_default_tab_width_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓class C
                {
                	System.Tuple<int, string> value;
                }↑
                """,
                """
                class C
                {
                	System.Tuple<
                		int,
                		string
                	> value;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_nondefault_tab_width_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                class C
                {
                	System.Tuple<int, string> value;
                }
                """
            );

    [Test]
    public Task Fix_nondefault_tab_width_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                ↓class C
                {
                	System.Tuple<int, string> value;
                }↑
                """,
                """
                class C
                {
                	System.Tuple<
                		int,
                		string
                	> value;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_tab_fixed_width_at_limit_in_space_mode() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentSize(3)
            .WithMaxLineLength(37)
            .VerifyAsync(
                """
                class C
                {
                   System.Tuple<int,	string> value;
                }
                """
            );

    [Test]
    public Task Fix_inline_tab_fixed_width_one_above_limit_in_space_mode() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(3)
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                ↓class C
                {
                   System.Tuple<int,	string> value;
                }↑
                """,
                """
                class C
                {
                   System.Tuple<
                      int,
                      string
                   > value;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_mixed_tab_space_prefix_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentSize(3)
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                class C
                {
                	 System.Tuple<int, string> value;
                }
                """
            );

    [Test]
    public Task Fix_mixed_tab_space_prefix_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(3)
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓class C
                {
                	 System.Tuple<int, string> value;
                }↑
                """,
                """
                class C
                {
                	 System.Tuple<
                      int,
                      string
                   > value;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_utf16_suffix_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                class C
                {
                    System.Tuple<int, string> value; /* 😀 */
                }
                """
            );

    [Test]
    public Task Fix_utf16_surrogate_pair_counts_as_two_units() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<int, string> value; /* 😀 */
                }↑
                """,
                """
                class C
                {
                    System.Tuple<
                        int,
                        string
                    > value; /* 😀 */
                }
                """
            );

    [Test]
    public Task Fix_two_space_owned_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class C
                {
                  System.Tuple<
                        int,
                      string
                 > value;
                }↑
                """,
                """
                class C
                {
                  System.Tuple<
                    int,
                    string
                  > value;
                }
                """
            );

    [Test]
    public Task Fix_tab_style_replaces_equal_visual_spaces_at_owned_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓class C
                {
                	System.Tuple<
                      int,
                      string
                   > value;
                }↑
                """,
                """
                class C
                {
                	System.Tuple<
                		int,
                		string
                	> value;
                }
                """
            );

    [Test]
    public Task Fix_space_style_replaces_tabs_at_owned_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple<
                		int,
                		string
                	> value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<
                        int,
                        string
                    > value;
                }
                """
            );

    [Test]
    public Task Fix_explicit_lf_normalizes_existing_and_introduced_owned_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C\n{\n    System.Tuple<int,\r\nstring\r> value;\n}↑",
                "class C\n{\n    System.Tuple<\n        int,\n        string\n    > value;\n}"
            );

    [Test]
    public Task Fix_explicit_crlf_normalizes_canonical_owned_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓class C\r\n{\r\n    System.Tuple<\n        int,\n        string\n    > value;\r\n}↑",
                "class C\r\n{\r\n    System.Tuple<\r\n        int,\r\n        string\r\n    > value;\r\n}"
            );

    [Test]
    public Task Fix_explicit_cr_normalizes_existing_and_introduced_owned_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓class C\r{\r    System.Tuple<int,\r\nstring\n> value;\r}↑",
                "class C\r{\r    System.Tuple<\r        int,\r        string\r    > value;\r}"
            );

    [Test]
    public Task Fix_infers_crlf_for_introduced_owned_breaks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓class C\r\n{\r\n    System.Tuple<int,\r\nstring> value;\r\n}↑",
                "class C\r\n{\r\n    System.Tuple<\r\n        int,\r\n        string\r\n    > value;\r\n}"
            );

    [Test]
    public Task Fix_infers_cr_for_introduced_owned_breaks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓class C\r{\r    System.Tuple<int,\rstring> value;\r}↑",
                "class C\r{\r    System.Tuple<\r        int,\r        string\r    > value;\r}"
            );

    [Test]
    public Task Fix_invalid_eol_setting_infers_first_source_ending() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "↓class C\r\n{\r\n    System.Tuple<int,\r\nstring> value;\r\n}↑",
                "class C\r\n{\r\n    System.Tuple<\r\n        int,\r\n        string\r\n    > value;\r\n}"
            );

    [Test]
    public Task No_diagnostic_for_unavoidable_overlong_canonical_entry() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    System.Tuple<
                        System.NotImplementedException
                    > value;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_unrelated_overlong_exterior_comment_line() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    System.Tuple<int> value; /* short
                This unrelated exterior comment line exceeds the configured width.
                */
                }
                """
            );
}

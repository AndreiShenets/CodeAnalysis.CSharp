using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterList;

[Skip("All current test classes are temporarily skipped.")]
public class ConfigurationTests
{
    [Test]
    public Task No_diagnostic_for_declaration_list_with_unseparated_exterior_declarations() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                class LongContainingDeclaration { class C<T> { } class LongFollowingDeclaration { } }
                """
            );

    [Test]
    public Task Fix_two_space_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class Outer
                {
                  class C<
                        T,
                        U
                    >
                  { }
                }↑
                """,
                """
                class Outer
                {
                  class C<
                    T,
                    U
                  >
                  { }
                }
                """
            );

    [Test]
    public Task Fix_tab_style_distinguishes_equal_visual_width_spaces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓class Outer
                {
                	class C<
                      T,
                      U
                   >
                	{ }
                }↑
                """,
                """
                class Outer
                {
                	class C<
                		T,
                		U
                	>
                	{ }
                }
                """
            );

    [Test]
    public Task Fix_space_style_replaces_tabs_at_owned_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<
                	T,
                	U
                >
                { }↑
                """,
                """
                class C<
                    T,
                    U
                >
                { }
                """
            );

    [Test]
    public Task Fix_comment_style_change_with_zero_visual_delta_preserves_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓class C<
                   /* first
                  irregular
                	 text */
                	T
                >
                { }↑
                """,
                """
                class C<
                	/* first
                  irregular
                	 text */
                	T
                >
                { }
                """
            );

    [Test]
    public Task Fix_tab_comment_delta_renders_space_remainder() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓class C<
                 /* first
                	 text
                  end */ T
                >
                { }↑
                """,
                """
                class C<
                	/* first
                		text
                	 end */
                	T
                >
                { }
                """
            );

    [Test]
    public Task Fix_explicit_lf_normalizes_existing_and_introduced_owned_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C<T,\r\n U\r>\r\n{ }↑",
                "class C<\n    T,\n    U\n>\r\n{ }"
            );

    [Test]
    public Task Fix_explicit_crlf_normalizes_canonical_owned_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓class C<\n    T,\n    U\n>\n{ }↑",
                "class C<\r\n    T,\r\n    U\r\n>\n{ }"
            );

    [Test]
    public Task Fix_explicit_cr_normalizes_existing_and_introduced_owned_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓class C<T,\r\n U\n>\n{ }↑",
                "class C<\r    T,\r    U\r>\n{ }"
            );

    [Test]
    public Task Fix_infers_crlf_for_introduced_breaks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓class C<T,\r\nU>\r\n{ }↑",
                "class C<\r\n    T,\r\n    U\r\n>\r\n{ }"
            );

    [Test]
    public Task Fix_infers_cr_for_introduced_breaks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓class C<T,\rU>\r{ }↑",
                "class C<\r    T,\r    U\r>\r{ }"
            );

    [Test]
    public Task Fix_invalid_eol_setting_infers_first_source_ending() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "// first\r\n↓class C<T,\nU>\n{ }↑",
                "// first\r\nclass C<\r\n    T,\n    U\r\n>\n{ }"
            );

    [Test]
    public Task Fix_configured_eol_does_not_change_delegated_comment_or_entry_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓interface I<in\r\n /* delegated\r bytes */ T,\r\nout U>\r\n{ }↑",
                "interface I<\n    in\r\n /* delegated\r bytes */ T,\n    out U\n>\r\n{ }"
            );

    [Test]
    public Task No_diagnostic_for_line_one_below_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(14)
            .VerifyAsync(
                """
                class C<T, U>
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_line_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(13)
            .VerifyAsync(
                """
                class C<T, U>
                { }
                """
            );

    [Test]
    public Task Fix_line_one_above_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(12)
            .VerifyAsync(
                """
                ↓class C<T, U>
                { }↑
                """,
                """
                class C<
                    T,
                    U
                >
                { }
                """
            );

    [Test]
    public Task Fix_full_line_prefix_pressure_at_final_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓public partial class C<T, U>
                { }↑
                """,
                """
                public partial class C<
                    T,
                    U
                >
                { }
                """
            );

    [Test]
    public Task Fix_full_line_suffix_pressure_preserves_parent_owned_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓class C<T, U> /* suffix */
                { }↑
                """,
                """
                class C<
                    T,
                    U
                > /* suffix */
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_default_tab_width_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithMaxLineLength(17)
            .VerifyAsync(
                """
                class Outer
                {
                	class C<T, U>
                	{ }
                }
                """
            );

    [Test]
    public Task Fix_default_tab_width_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                ↓class Outer
                {
                	class C<T, U>
                	{ }
                }↑
                """,
                """
                class Outer
                {
                	class C<
                		T,
                		U
                	>
                	{ }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_nondefault_tab_width_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class Outer
                {
                	class C<T, U>
                	{ }
                }
                """
            );

    [Test]
    public Task Fix_nondefault_tab_width_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(15)
            .VerifyAsync(
                """
                ↓class Outer
                {
                	class C<T, U>
                	{ }
                }↑
                """,
                """
                class Outer
                {
                	class C<
                		T,
                		U
                	>
                	{ }
                }
                """
            );

    [Test]
    public Task Fix_inline_tab_contributes_configured_width_in_space_mode() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(3)
            .WithMaxLineLength(14)
            .VerifyAsync(
                """
                ↓class C<T,	U>
                { }↑
                """,
                """
                class C<
                   T,
                   U
                >
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_mixed_tab_space_prefix_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentSize(3)
            .WithMaxLineLength(17)
            .VerifyAsync(
                """
                class Outer
                {
                	 class C<T, U>
                   { }
                }
                """
            );

    [Test]
    public Task Fix_mixed_tab_space_prefix_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(3)
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                ↓class Outer
                {
                	 class C<T, U>
                   { }
                }↑
                """,
                """
                class Outer
                {
                	 class C<
                      T,
                      U
                   >
                   { }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_utf16_suffix_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(22)
            .VerifyAsync(
                """
                class C<T, U> /* 😀 */
                { }
                """
            );

    [Test]
    public Task Fix_utf16_surrogate_pair_counts_as_two_units() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(21)
            .VerifyAsync(
                """
                ↓class C<T, U> /* 😀 */
                { }↑
                """,
                """
                class C<
                    T,
                    U
                > /* 😀 */
                { }
                """
            );

    [Test]
    public Task Fix_canonical_indentation_before_width_without_extra_breaks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(12)
            .VerifyAsync(
                """
                ↓class C<
                            T,
                            U
                    >
                { }↑
                """,
                """
                class C<
                    T,
                    U
                >
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_exhausted_fallback_with_unavoidable_long_entry() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(12)
            .VerifyAsync(
                """
                class C<
                    TUnavoidablyLongParameterName
                >
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_unrelated_overlong_exterior_comment_line() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C<T, U> /* short
                This exterior comment line is longer than the configured width.
                */
                { }
                """
            );

    [Test]
    public Task Fix_attribute_boundaries_before_exhausted_delegated_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓class C<
                    [A("This delegated attribute argument remains unavoidably long.")] T
                >
                { }

                class AAttribute : System.Attribute
                {
                    public
                        AAttribute(
                            string value
                        )
                    { }
                }↑
                """,
                """
                class C<
                    [
                        A("This delegated attribute argument remains unavoidably long.")
                    ]
                    T
                >
                { }

                class AAttribute : System.Attribute
                {
                    public
                        AAttribute(
                            string value
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_wide_preserved_inline_whitespace_contributes_to_width_trigger() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                ↓class C<T,     U>
                { }↑
                """,
                """
                class C<
                    T,
                    U
                >
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_explicit_crlf_canonical_list() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("crlf")
            .VerifyAsync("class C<\r\n    T,\r\n    U\r\n>\n{ }");

    [Test]
    public Task No_diagnostic_for_explicit_cr_canonical_list() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("cr")
            .VerifyAsync("class C<\r    T,\r    U\r>\n{ }");

    [Test]
    public Task Fix_without_existing_eol_uses_lf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(16)
            .VerifyAsync(
                "↓class C<T, U> { }↑",
                "class C<\n    T,\n    U\n> { }"
            );
}

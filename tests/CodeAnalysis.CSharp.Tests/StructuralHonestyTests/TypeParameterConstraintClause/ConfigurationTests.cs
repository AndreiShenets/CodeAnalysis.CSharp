using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterConstraintClause;

public class ConfigurationTests
{
    [Test]
    public Task Fix_invalid_indent_style_uses_spaces_with_custom_size() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("invalid")
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class C<T>
                  where T
                : class
                { }↑
                """,
                """
                class C<T>
                  where T
                    : class
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_case_insensitive_tab_configuration() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("TaB")
            .WithIndentSize(2)
            .VerifyAsync(
                """
                class C<T>
                	where T
                		: class,
                		new()
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_clause_one_below_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                class C<T>
                    where T : class, new()
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_clause_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                class C<T>
                    where T : class, new()
                { }
                """
            );

    [Test]
    public Task Fix_clause_one_above_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                ↓class C<T>
                    where T : class, new()
                { }↑
                """,
                """
                class C<T>
                    where T
                        : class,
                        new()
                { }
                """
            );

    [Test]
    public Task Fix_section_placement_removes_prefix_pressure_preserving_base_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓class C<T>
                    : System.IDisposable where T : class, new()
                {
                    public void Dispose() { }
                }↑
                """,
                """
                class C<T>
                    : System.IDisposable
                    where T : class, new()
                {
                    public void Dispose() { }
                }
                """
            );

    [Test]
    public Task Fix_full_line_suffix_pressure_preserves_parent_owned_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓class C<T>
                    where T : class /* suffix */
                { }↑
                """,
                """
                class C<T>
                    where T
                        : class /* suffix */
                { }
                """
            );

    [Test]
    public Task Fix_section_placement_removes_single_constraint_prefix_pressure() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(39)
            .VerifyAsync(
                """
                ↓class C<T>
                    : System.IDisposable where T : class
                {
                    public void Dispose() { }
                }↑
                """,
                """
                class C<T>
                    : System.IDisposable
                    where T : class
                {
                    public void Dispose() { }
                }
                """
            );

    [Test]
    public Task Fix_root_separation_preserves_fitting_clause_with_following_declaration() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓class C<T>
                    where T : class { } class Following { }↑
                """,
                """
                class C<T>
                    where T : class { }
                class Following { }
                """
            );

    [Test]
    public Task Fix_two_space_owned_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class C<T>
                  where
                T
                : class
                , new()
                { }↑
                """,
                """
                class C<T>
                  where
                    T
                    : class
                    ,
                    new()
                { }
                """
            );

    [Test]
    public Task Fix_tab_style_replaces_equal_width_spaces_at_owned_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓class C<T>
                	where
                      T
                      : class
                      ,
                      new()
                { }↑
                """,
                """
                class C<T>
                	where
                		T
                		: class
                		,
                		new()
                { }
                """
            );

    [Test]
    public Task Fix_space_style_replaces_tabs_at_owned_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T>
                    where T
                		: class,
                		new()
                { }↑
                """,
                """
                class C<T>
                    where T
                        : class,
                        new()
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_default_tab_width_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                class C<T>
                	where T : class, new()
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_nondefault_tab_width_and_inline_tab_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                class C<T>
                	where T : class,	new()
                { }
                """
            );

    [Test]
    public Task Fix_nondefault_tab_width_and_mixed_inline_whitespace() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                ↓class C<T>
                	where T : class,	new()
                { }↑
                """,
                """
                class C<T>
                	where T
                		: class,
                		new()
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_utf16_suffix_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                class C<T>
                    where T : class, new() /* 😀 */
                { }
                """
            );

    [Test]
    public Task Fix_utf16_surrogate_pair_suffix_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                ↓class C<T>
                    where T : class, new() /* 😀 */
                { }↑
                """,
                """
                class C<T>
                    where T
                        : class,
                        new() /* 😀 */
                { }
                """
            );

    [Test]
    public Task Fix_explicit_lf_owned_endings_keeps_delegated_and_exterior_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C<T>\r\n    where T : class,\r\nnew\r(\r\n)\r\n{ }↑",
                "class C<T>\n    where T\n        : class,\n        new\r(\r\n)\r\n{ }"
            );

    [Test]
    public Task Fix_explicit_crlf_owned_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓class C<T>\n    where T\n        : class,\n        new()\n{ }↑",
                "class C<T>\r\n    where T\r\n        : class,\r\n        new()\n{ }"
            );

    [Test]
    public Task Fix_explicit_cr_owned_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓class C<T>\n    where T : class,\r\nnew()\n{ }↑",
                "class C<T>\r    where T\r        : class,\r        new()\n{ }"
            );

    [Test]
    public Task Fix_inferred_crlf_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓class C<T>\r\n    where T : class,\r\nnew()\r\n{ }↑",
                "class C<T>\r\n    where T\r\n        : class,\r\n        new()\r\n{ }"
            );

    [Test]
    public Task Fix_invalid_eol_setting_infers_cr_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "↓class C<T>\r    where T : class,\rnew()\r{ }↑",
                "class C<T>\r    where T\r        : class,\r        new()\r{ }"
            );

    [Test]
    public Task Fix_standalone_comment_tab_remainder_and_nonleading_tab_preservation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓class C<T>
                	where T
                		:
                 /* first
                	 text	content
                  end */ class
                { }↑
                """,
                """
                class C<T>
                	where T
                		:
                		/* first
                			text	content
                		 end */
                		class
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
                ↓class C<T>
                	where T
                		:
                      /* guard
                  irregular
                	 bytes */
                		class
                { }↑
                """,
                """
                class C<T>
                	where T
                		:
                		/* guard
                  irregular
                	 bytes */
                		class
                { }
                """
            );

    [Test]
    public Task Fix_exhausted_constraint_width_composes_nested_type_argument_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                ↓class C<T>
                    where T
                        : System.Collections.Generic.IEnumerable<
                System.Collections.Generic.Dictionary<int, string>
                >
                { }↑
                """,
                """
                class C<T>
                    where T
                        : System.Collections.Generic.IEnumerable<
                            System.Collections.Generic.Dictionary<
                                int,
                                string
                            >
                        >
                { }
                """
            );
}

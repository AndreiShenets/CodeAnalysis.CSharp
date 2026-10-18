using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.GenericName;

public class ConfigurationTests
{
    [Test]
    public Task Fix_two_space_protected_opener_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class C
                {
                  System.Tuple // name
                <int> value;
                }↑
                """,
                """
                class C
                {
                  System.Tuple // name
                    <int> value;
                }
                """
            );

    [Test]
    public Task Fix_tab_style_replaces_equal_visual_spaces_at_protected_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓class C
                {
                	System.Tuple // name
                      <int> value;
                }↑
                """,
                """
                class C
                {
                	System.Tuple // name
                		<int> value;
                }
                """
            );

    [Test]
    public Task Fix_space_style_replaces_tabs_at_protected_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple // name
                		<int> value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple // name
                        <int> value;
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_canonical_tab_protected_opener() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                class C
                {
                	System.Tuple // name
                		<int> value;
                }
                """
            );

    [Test]
    public Task Fix_explicit_lf_at_protected_opener_preserves_inline_child() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C\n{\n    System.Tuple // name\r\n        <int> value;\n}↑",
                "class C\n{\n    System.Tuple // name\n        <int> value;\n}"
            );

    [Test]
    public Task Fix_explicit_crlf_at_protected_opener_preserves_inline_child() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓class C\r\n{\r\n    System.Tuple // name\n        <int> value;\r\n}↑",
                "class C\r\n{\r\n    System.Tuple // name\r\n        <int> value;\r\n}"
            );

    [Test]
    public Task Fix_explicit_cr_at_protected_opener_preserves_inline_child() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓class C\r{\r    System.Tuple // name\n        <int> value;\r}↑",
                "class C\r{\r    System.Tuple // name\r        <int> value;\r}"
            );

    [Test]
    public Task Fix_inferred_crlf_at_new_protected_opener_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓class C\r\n{\r\n    System.Tuple /* first\r\n       last */ <int> value;\r\n}↑",
                "class C\r\n{\r\n    System.Tuple /* first\r\n       last */\r\n        <int> value;\r\n}"
            );

    [Test]
    public Task Fix_invalid_eol_setting_infers_cr_at_new_protected_opener_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "↓class C\r{\r    System.Tuple /* first\r       last */ <int> value;\r}↑",
                "class C\r{\r    System.Tuple /* first\r       last */\r        <int> value;\r}"
            );

    [Test]
    public Task Fix_join_before_width_at_exact_limit_leaves_list_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple
                        <int, string> value;
                }↑
                """,
                """
                class C
                {
                    System.Tuple<int, string> value;
                }
                """
            );

    [Test]
    public Task Fix_join_before_width_one_above_limit_chops_without_detaching_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Tuple
                        <int, string> value;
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
}

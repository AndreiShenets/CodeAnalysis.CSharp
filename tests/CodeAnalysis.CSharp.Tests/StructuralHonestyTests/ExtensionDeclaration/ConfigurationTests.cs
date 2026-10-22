using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ExtensionDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class ConfigurationTests
{
    [Test]
    public Task No_diagnostic_for_default_tabs_in_full_line_width_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                static class Extensions
                {
                	extension<T>(T value)	where T : class
                	{ }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_utf16_comment_suffix_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                static class Extensions
                {
                    extension<T>(T value) where T : class /* 😀 */
                    { }
                }
                """
            );

    [Test]
    public Task Fix_utf16_comment_suffix_one_above_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(49)
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                    extension<T>(T value) where T : class /* 😀 */
                    { }
                }↑
                """,
                """
                static class Extensions
                {
                    extension<T>(T value)
                        where T : class /* 😀 */
                    { }
                }
                """
            );

    [Test]
    public Task Fix_two_space_section_and_clause_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                  extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)
                where T : class,
                new() where U : class
                  { }
                }↑
                """,
                """
                static class Extensions
                {
                  extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)
                    where T
                      : class,
                      new()
                    where U : class
                  { }
                }
                """
            );

    [Test]
    public Task Fix_custom_tab_size_replaces_equal_visual_width_section_spaces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                	extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)
                      where T
                         : class,
                         new()
                      where U : class
                	{ }
                }↑
                """,
                """
                static class Extensions
                {
                	extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)
                		where T
                			: class,
                			new()
                		where U : class
                	{ }
                }
                """
            );

    [Test]
    public Task Fix_explicit_lf_section_endings_preserves_final_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓static class Extensions\r\n{\r\n    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)\r\nwhere T : class\r\nwhere U : class\r\n\r\n  { }\r\n}↑",
                "static class Extensions\r\n{\r\n    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)\n        where T : class\n        where U : class\r\n\r\n  { }\r\n}"
            );

    [Test]
    public Task Fix_explicit_crlf_section_endings_preserves_final_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓static class Extensions\n{\n    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)\nwhere T : class\nwhere U : class\n\n  { }\n}↑",
                "static class Extensions\n{\n    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)\r\n        where T : class\r\n        where U : class\n\n  { }\n}"
            );

    [Test]
    public Task Fix_explicit_cr_section_endings_preserves_final_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓static class Extensions\n{\n    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)\nwhere T : class\nwhere U : class\n\n  { }\n}↑",
                "static class Extensions\n{\n    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)\r        where T : class\r        where U : class\n\n  { }\n}"
            );

    [Test]
    public Task Fix_infers_lf_for_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓static class Extensions\n{\n    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value) where T : class\nwhere U : class\n    { }\n}↑",
                "static class Extensions\n{\n    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)\n        where T : class\n        where U : class\n    { }\n}"
            );

    [Test]
    public Task Fix_infers_crlf_for_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓static class Extensions\r\n{\r\n    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value) where T : class\r\nwhere U : class\r\n    { }\r\n}↑",
                "static class Extensions\r\n{\r\n    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)\r\n        where T : class\r\n        where U : class\r\n    { }\r\n}"
            );

    [Test]
    public Task Fix_invalid_eol_configuration_infers_cr_for_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "↓static class Extensions\r{\r    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value) where T : class\rwhere U : class\r    { }\r}↑",
                "static class Extensions\r{\r    extension<T, U>(System.Collections.Generic.KeyValuePair<T, U> value)\r        where T : class\r        where U : class\r    { }\r}"
            );

    [Test]
    public Task No_diagnostic_for_custom_tabs_in_full_line_width_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                static class Extensions
                {
                	extension<T>(T value)	where T : class
                	{ }
                }
                """
            );

    [Test]
    public Task Fix_custom_tabs_in_full_line_width_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(41)
            .VerifyAsync(
                """
                ↓static class Extensions
                {
                	extension<T>(T value)	where T : class
                	{ }
                }↑
                """,
                """
                static class Extensions
                {
                	extension<T>(T value)
                		where T : class
                	{ }
                }
                """
            );
}

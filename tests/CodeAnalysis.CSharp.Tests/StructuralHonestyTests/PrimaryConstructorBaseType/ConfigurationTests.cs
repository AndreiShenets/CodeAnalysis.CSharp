using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.PrimaryConstructorBaseType;

[Skip("All current test classes are temporarily skipped.")]
public class ConfigurationTests
{
    [Test]
    public Task Fix_protected_opener_uses_custom_space_size() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class B(int value) { }
                class C(int value)
                  : B // arguments
                        (value)
                { }↑
                """,
                """
                class B(int value) { }
                class C(int value)
                  : B // arguments
                    (value)
                { }
                """
            );

    [Test]
    public Task Fix_protected_opener_replaces_equal_visual_spaces_with_tabs() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓class B(int value) { }
                class C(int value)
                	: B // arguments
                      (value)
                { }↑
                """,
                """
                class B(int value) { }
                class C(int value)
                	: B // arguments
                		(value)
                { }
                """
            );

    [Test]
    public Task Fix_protected_opener_replaces_equal_visual_tabs_with_spaces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class B(int value) { }
                class C(int value)
                    : B // arguments
                		(value)
                { }↑
                """,
                """
                class B(int value) { }
                class C(int value)
                    : B // arguments
                        (value)
                { }
                """
            );

    [Test]
    public Task Fix_owned_eol_to_lf_preserves_trailing_comment_internal_cr() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class B { }\nclass C()\n    : B /* exact\r interior */\r\n        ()\n{ }↑",
                "class B { }\nclass C()\n    : B /* exact\r interior */\n        ()\n{ }"
            );

    [Test]
    public Task Fix_owned_eol_to_crlf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓class B { }\r\nclass C()\r\n    : B // arguments\n        ()\r\n{ }↑",
                "class B { }\r\nclass C()\r\n    : B // arguments\r\n        ()\r\n{ }"
            );

    [Test]
    public Task Fix_owned_eol_to_cr() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓class B { }\rclass C()\r    : B // arguments\n        ()\r{ }↑",
                "class B { }\rclass C()\r    : B // arguments\r        ()\r{ }"
            );

    [Test]
    public Task Fix_new_boundary_eol_infers_crlf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓class B { }\r\nclass C()\r\n    : B /* exact\r interior */ ()\r\n{ }↑",
                "class B { }\r\nclass C()\r\n    : B /* exact\r interior */\r\n        ()\r\n{ }"
            );

    [Test]
    public Task Fix_invalid_eol_setting_infers_cr() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "↓class B { }\rclass C()\r    : B /* exact\n interior */ ()\r{ }↑",
                "class B { }\rclass C()\r    : B /* exact\n interior */\r        ()\r{ }"
            );
}

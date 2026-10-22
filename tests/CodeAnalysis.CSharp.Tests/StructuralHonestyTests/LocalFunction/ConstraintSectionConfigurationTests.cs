using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.LocalFunction;

[Skip("All current test classes are temporarily skipped.")]
public class ConstraintSectionConfigurationTests
{
    [Test]
    public Task Fix_tab_section_width_stops_at_custom_visual_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                ↓class C
                {
                	void M()
                	{
                		void Local<T>(int value) where T : class, new() { }
                	}
                }↑
                """,
                """
                class C
                {
                	void M()
                	{
                		void Local<T>(int value)
                			where T : class, new() { }
                	}
                }
                """
            );

    [Test]
    public Task Fix_tab_section_starts_replace_equal_width_spaces_with_custom_size() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓class C
                {
                	void M()
                	{
                		void Local<T, U>()
                         where T
                            : class,
                            new() where U : class { }
                	}
                }↑
                """,
                """
                class C
                {
                	void M()
                	{
                		void Local<T, U>()
                			where T
                				: class,
                				new()
                			where U : class { }
                	}
                }
                """
            );

    [Test]
    public Task Fix_two_space_section_baseline_ignores_authored_tabs() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓class C
                {
                  void M()
                  {
                    void Local<T, U>()
                			where T : class where U : class { }
                  }
                }↑
                """,
                """
                class C
                {
                  void M()
                  {
                    void Local<T, U>()
                      where T : class
                      where U : class { }
                  }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_tab_section_with_custom_size_and_preserved_arrow() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                class C
                {
                	void M()
                	{
                		T Local<T, U>()
                			where T : class, new()
                			where U : class =>

                new T();
                	}
                }
                """
            );

    [Test]
    public Task Fix_configured_lf_section_endings_preserves_final_exterior_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C\n{\n    void M()\n    {\n        void Local<T, U>()\r\n            where T : class\r\n            where U : class /* exterior\r\n exact */ { }\n    }\n}↑",
                "class C\n{\n    void M()\n    {\n        void Local<T, U>()\n            where T : class\n            where U : class /* exterior\r\n exact */ { }\n    }\n}"
            );

    [Test]
    public Task Fix_configured_crlf_section_endings_preserves_final_arrow_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓class C\r\n{\r\n    void M()\r\n    {\r\n        T Local<T, U>()\n            where T : class\n            where U : class =>\n\n  default\r;\r\n    }\r\n}↑",
                "class C\r\n{\r\n    void M()\r\n    {\r\n        T Local<T, U>()\r\n            where T : class\r\n            where U : class =>\n\n  default\r;\r\n    }\r\n}"
            );

    [Test]
    public Task Fix_configured_cr_section_endings_preserves_opaque_constructor_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓class C\r{\r    void M()\r    {\r        void Local<T, U>()\n            where T\n                : class,\n                new\r\n(\n)\n            where U : class { }\r    }\r}↑",
                "class C\r{\r    void M()\r    {\r        void Local<T, U>()\r            where T\r                : class,\r                new\r\n(\n)\r            where U : class { }\r    }\r}"
            );

    [Test]
    public Task Fix_inferred_lf_section_endings_apply_to_introduced_sibling_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓class C\n{\n    void M()\n    {\n        void Local<T, U>()\nwhere T : class where U : class { }\n    }\n}↑",
                "class C\n{\n    void M()\n    {\n        void Local<T, U>()\n            where T : class\n            where U : class { }\n    }\n}"
            );

    [Test]
    public Task Fix_inferred_crlf_section_endings_apply_to_introduced_sibling_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓class C\r\n{\r\n    void M()\r\n    {\r\n        void Local<T, U>()\r\nwhere T : class where U : class { }\r\n    }\r\n}↑",
                "class C\r\n{\r\n    void M()\r\n    {\r\n        void Local<T, U>()\r\n            where T : class\r\n            where U : class { }\r\n    }\r\n}"
            );

    [Test]
    public Task Fix_inferred_cr_section_endings_apply_to_introduced_sibling_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓class C\r{\r    void M()\r    {\r        void Local<T, U>()\rwhere T : class where U : class { }\r    }\r}↑",
                "class C\r{\r    void M()\r    {\r        void Local<T, U>()\r            where T : class\r            where U : class { }\r    }\r}"
            );

    [Test]
    public Task Fix_configured_crlf_section_preserves_mixed_directive_terminators_and_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓class C\r\n{\r\n    void M()\r\n    {\r\n        void Local<T, U>()\n\n #region Constraints  \r\r\n\nwhere T : class\n\n #pragma warning disable CS0618  \n\nwhere U : class\n #endregion  \r   { }\r\n    }\r\n}↑",
                "class C\r\n{\r\n    void M()\r\n    {\r\n        void Local<T, U>()\r\n #region Constraints  \r            where T : class\r\n #pragma warning disable CS0618  \n            where U : class\n #endregion  \r   { }\r\n    }\r\n}"
            );
}

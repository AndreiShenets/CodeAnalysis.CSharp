using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ConstructorDeclaration;

public class ConfigurationTests
{
    [Test]
    public Task Fix_configured_lf_preserves_directive_crlf_and_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols("ACTIVE")
            .VerifyAsync(
                "class C\r\n{\r\n    ↓ASCA0001↓C() ↓ASCA0001↓:\r\n#if ACTIVE\r\n\r\nbase↓(\r\n\r\n)↑↑\r\n#else\r\n  base (  )\r\n#endif\r\n { }↑\r\n}",
                "class C\r\n{\r\n    C() :\n#if ACTIVE\r\n        base(\n        )\n#else\r\n  base (  )\r\n#endif\r\n    { }\r\n}"
            );

    [Test]
    public Task Fix_configured_crlf_normalizes_owned_boundaries_only() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "class C\n{\n    ↓ASCA0001↓public\nC(int x) : base() ↓=> // body\nSystem.GC.KeepAlive(x)↑\n ;↑\n}",
                "class C\n{\n    public\r\n        C(int x)\r\n        : base()\r\n        => // body\r\n            System.GC.KeepAlive(x)\r\n    ;\n}"
            );

    [Test]
    public Task Fix_configured_cr_preserves_attached_comment_internal_eol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "class C\n{\n    ↓ASCA0001↓C() ↓: /* attached\r\n exact */\nbase()↑ { }↑\n}",
                "class C\n{\n    C() : /* attached\r\n exact */\r        base()\r    { }\n}"
            );

    [Test]
    public Task Fix_inferred_crlf_applies_to_new_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "class C\r\n{\r\n    ↓public\r\nC() : base() { }↑\r\n}",
                "class C\r\n{\r\n    public\r\n        C()\r\n        : base()\r\n    { }\r\n}"
            );

    [Test]
    public Task Fix_invalid_style_and_eol_use_space_and_inferred_cr_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("invalid")
            .WithEndOfLine("unset")
            .VerifyAsync(
                "class C\r{\r ↓public\rC() : base() { }↑\r}",
                "class C\r{\r    public\r        C()\r        : base()\r    { }\r}"
            );

    [Test]
    public Task Fix_tab_width_counts_custom_size_at_initializer_argument_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(21)
            .VerifyAsync(
                """
                class C : System.Exception
                {
                	C()
                		: base↓("123456")↑
                	{ }
                }
                """,
                """
                class C : System.Exception
                {
                	C()
                		: base(
                			"123456"
                		)
                	{ }
                }
                """
            );

    [Test]
    public Task Fix_conditional_initializer_active_first_branch_preserves_disabled_second() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    ↓ASCA0001↓C(string value) ↓ASCA0001↓:
                #if FIRST
                base↓(

                value)↑↑
                #else
                   base ( "disabled" )
                #endif
                { }↑
                }
                """,
                """
                class C : System.Exception
                {
                    C(string value) :
                #if FIRST
                        base(
                            value
                        )
                #else
                   base ( "disabled" )
                #endif
                    { }
                }
                """
            );

    [Test]
    public Task Fix_conditional_initializer_active_second_branch_preserves_disabled_first() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    ↓ASCA0001↓C(string value) ↓:
                #if FIRST
                base(

                value)
                #else
                   base ( "disabled" )↑
                #endif
                { }↑
                }
                """,
                """
                class C : System.Exception
                {
                    C(string value) :
                #if FIRST
                base(

                value)
                #else
                        base ( "disabled" )
                #endif
                    { }
                }
                """
            );
}

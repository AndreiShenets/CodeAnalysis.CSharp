using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RefType;

[Skip("All current test classes are temporarily skipped.")]
public sealed class ConfigurationTests
{
    [Test]
    public Task Fix_composed_infers_crlf_preserving_existing_ref_type_cr() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓class C\r\n{\r\n    public\r\n\r\nref\r readonly int M() { throw new System.Exception(); }\r\n}↑",
                "class C\r\n{\r\n    public\r\n        ref\r        readonly int M()\r\n    {\r\n        throw new System.Exception();\r\n    }\r\n}"
            );

    [Test]
    public Task Fix_composed_infers_cr_preserving_existing_ref_type_lf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓class C\r{\r    public\r\rref\n readonly int M() { throw new System.Exception(); }\r}↑",
                "class C\r{\r    public\r        ref\n        readonly int M()\r    {\r        throw new System.Exception();\r    }\r}"
            );

    [Test]
    public Task Fix_composed_normalizes_owned_endings_preserving_comment_interior_cr() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class C\n{\n    public\r\n\r\nref // retained\r\n\r\n readonly /* interior\runchanged */\r int M() { throw new System.Exception(); }\n}↑",
                "class C\n{\n    public\n        ref // retained\n        readonly /* interior\runchanged */\n        int M()\n    {\n        throw new System.Exception();\n    }\n}"
            );

    [Test]
    public Task No_diagnostic_for_tab_continuations_at_both_boundaries() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .VerifyAsync(
                """
                abstract class C
                {
                	public abstract ref
                		readonly
                		int M();
                }
                """
            );

    [Test]
    public Task Fix_equal_visual_spaces_to_tabs_at_both_boundaries_preserves_comment_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .VerifyAsync(
                """
                ↓abstract class C
                {
                	public abstract ref
                        /* first
                 	 irregular	interior */
                        readonly
                        /* second
                   irregular	interior */
                        int M();
                }↑
                """,
                """
                abstract class C
                {
                	public abstract ref
                		/* first
                 	 irregular	interior */
                		readonly
                		/* second
                   irregular	interior */
                		int M();
                }
                """
            );

    [Test]
    public Task Fix_equal_visual_tabs_to_spaces_at_both_boundaries_preserves_comment_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓abstract class C
                {
                    public abstract ref
                		/* first
                	 irregular	interior */
                		readonly
                		/* second
                  irregular	interior */
                		int M();
                }↑
                """,
                """
                abstract class C
                {
                    public abstract ref
                        /* first
                	 irregular	interior */
                        readonly
                        /* second
                  irregular	interior */
                        int M();
                }
                """
            );

    [Test]
    public Task Fix_custom_space_size_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                ↓abstract class C
                {
                  public abstract ref
                        readonly
                int M();
                }↑
                """,
                """
                abstract class C
                {
                  public abstract ref
                    readonly
                    int M();
                }
                """
            );

    [Test]
    public Task Fix_custom_tab_size_shifts_comments_with_tabs_and_space_remainders() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓abstract class C
                {
                	public abstract ref
                 /* first
                	  nested
                  end */ readonly
                 /* second
                	  nested
                  end */ int M();
                }↑
                """,
                """
                abstract class C
                {
                	public abstract ref
                		/* first
                			 nested
                		 end */
                		readonly
                		/* second
                			 nested
                		 end */
                		int M();
                }
                """
            );

    [Test]
    public Task Fix_custom_tab_size_negative_comment_delta_saturates_at_zero() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓abstract class C
                {
                	public abstract ref
                			 /* first
                 clamp
                			  nested */ readonly
                			 /* second
                  clamp
                			  nested */ int M();
                }↑
                """,
                """
                abstract class C
                {
                	public abstract ref
                		/* first
                clamp
                		 nested */
                		readonly
                		/* second
                clamp
                		 nested */
                		int M();
                }
                """
            );

    [Test]
    public Task Fix_existing_owned_endings_to_lf_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓abstract class C\r\n{\r\n    public abstract ref\r\n        readonly\r        int M();\r\n}↑",
                "abstract class C\r\n{\r\n    public abstract ref\n        readonly\n        int M();\r\n}"
            );

    [Test]
    public Task Fix_existing_owned_endings_to_crlf_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓abstract class C\n{\n    public abstract ref\n        readonly\r        int M();\n}↑",
                "abstract class C\n{\n    public abstract ref\r\n        readonly\r\n        int M();\n}"
            );

    [Test]
    public Task Fix_existing_owned_endings_to_cr_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓abstract class C\n{\n    public abstract ref\n        readonly\r\n        int M();\n}↑",
                "abstract class C\n{\n    public abstract ref\r        readonly\r        int M();\n}"
            );

    [Test]
    public Task Fix_introduced_owned_endings_to_lf_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓abstract class C\r\n{\r\n    public abstract ref /* first\rkeep */ readonly /* second\r\nkeep */ int M();\r\n}↑",
                "abstract class C\r\n{\r\n    public abstract ref /* first\rkeep */\n        readonly /* second\r\nkeep */\n        int M();\r\n}"
            );

    [Test]
    public Task Fix_introduced_owned_endings_to_crlf_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓abstract class C\n{\n    public abstract ref /* first\rkeep */ readonly /* second\nkeep */ int M();\n}↑",
                "abstract class C\n{\n    public abstract ref /* first\rkeep */\r\n        readonly /* second\nkeep */\r\n        int M();\n}"
            );

    [Test]
    public Task Fix_introduced_owned_endings_to_cr_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "↓abstract class C\n{\n    public abstract ref /* first\r\nkeep */ readonly /* second\nkeep */ int M();\n}↑",
                "abstract class C\n{\n    public abstract ref /* first\r\nkeep */\r        readonly /* second\nkeep */\r        int M();\n}"
            );

    [Test]
    public Task Fix_infers_lf_for_introduced_endings_and_preserves_existing_cr() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓abstract class C\n{\r    public abstract ref /* first\rkeep */ readonly\rint M();\r}↑",
                "abstract class C\n{\r    public abstract ref /* first\rkeep */\n        readonly\r        int M();\r}"
            );

    [Test]
    public Task Fix_infers_crlf_for_introduced_endings_and_preserves_existing_lf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓abstract class C\r\n{\n    public abstract ref /* first\rkeep */ readonly\nint M();\n}↑",
                "abstract class C\r\n{\n    public abstract ref /* first\rkeep */\r\n        readonly\n        int M();\n}"
            );

    [Test]
    public Task Fix_infers_cr_for_introduced_endings_and_preserves_existing_crlf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓abstract class C\r{\n    public abstract ref /* first\nkeep */ readonly\r\nint M();\n}↑",
                "abstract class C\r{\n    public abstract ref /* first\nkeep */\r        readonly\r\n        int M();\n}"
            );

    [Test]
    public Task Fix_infers_lf_before_type_and_preserves_existing_cr_after_ref() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓abstract class C\n{\r    public abstract ref\rreadonly /* second\rkeep */ int M();\r}↑",
                "abstract class C\n{\r    public abstract ref\r        readonly /* second\rkeep */\n        int M();\r}"
            );

    [Test]
    public Task Fix_infers_crlf_before_type_and_preserves_existing_lf_after_ref() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓abstract class C\r\n{\n    public abstract ref\nreadonly /* second\rkeep */ int M();\n}↑",
                "abstract class C\r\n{\n    public abstract ref\n        readonly /* second\rkeep */\r\n        int M();\n}"
            );

    [Test]
    public Task Fix_infers_cr_before_type_and_preserves_existing_crlf_after_ref() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "↓abstract class C\r{\n    public abstract ref\r\nreadonly /* second\nkeep */ int M();\n}↑",
                "abstract class C\r{\n    public abstract ref\r\n        readonly /* second\nkeep */\r        int M();\n}"
            );

    [Test]
    public Task No_diagnostic_for_unconfigured_mixed_owned_endings() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            "abstract class C\r\n{\n    public abstract ref\r        readonly\n        int M();\n}"
        );

    // Unsupported delegates isolate ref-type normalization from parent-owned width movement.
    [Test]
    public Task Fix_normalized_indentation_exceeds_limit_without_splitting_inline_keyword_type_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                ↓class C
                {
                    public delegate ref
                    readonly int M();
                }↑
                """,
                """
                class C
                {
                    public delegate ref
                        readonly int M();
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_overlong_ref_and_ref_readonly_types() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(1)
            .VerifyAsync(
                """
                class C
                {
                    public delegate ref readonly int UnavoidablyLongDeclarationName();
                    public delegate ref int AlsoUnavoidablyLongDeclarationName();
                }
                """
            );
}

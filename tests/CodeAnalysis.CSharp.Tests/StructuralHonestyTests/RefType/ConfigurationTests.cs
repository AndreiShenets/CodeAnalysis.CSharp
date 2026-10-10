using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RefType;

public sealed class ConfigurationTests
{
    [Test]
    public Task Fix_composed_infers_crlf_preserving_existing_ref_type_cr() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "class C\r\n{\r\n    ↓public\r\n\r\nref\r readonly int M() { throw new System.Exception(); }↑\r\n}",
                "class C\r\n{\r\n    public\r\n        ref\r        readonly int M()\r\n    {\r\n        throw new System.Exception();\r\n    }\r\n}"
            );

    [Test]
    public Task Fix_composed_infers_cr_preserving_existing_ref_type_lf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "class C\r{\r    ↓public\r\rref\n readonly int M() { throw new System.Exception(); }↑\r}",
                "class C\r{\r    public\r        ref\n        readonly int M()\r    {\r        throw new System.Exception();\r    }\r}"
            );

    [Test]
    public Task Fix_composed_normalizes_owned_endings_preserving_comment_interior_cr() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "class C\n{\n    ↓public\r\n\r\nref // retained\r\n\r\n readonly /* interior\runchanged */\r int M() { throw new System.Exception(); }↑\n}",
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
                abstract class C
                {
                	↓public abstract ref
                        /* first
                 	 irregular	interior */
                        readonly
                        /* second
                   irregular	interior */
                        int M();↑
                }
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
                abstract class C
                {
                    ↓public abstract ref
                		/* first
                	 irregular	interior */
                		readonly
                		/* second
                  irregular	interior */
                		int M();↑
                }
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
                abstract class C
                {
                  ↓public abstract ref
                        readonly
                int M();↑
                }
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
                abstract class C
                {
                	↓public abstract ref
                 /* first
                	  nested
                  end */ readonly
                 /* second
                	  nested
                  end */ int M();↑
                }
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
                abstract class C
                {
                	↓public abstract ref
                			 /* first
                 clamp
                			  nested */ readonly
                			 /* second
                  clamp
                			  nested */ int M();↑
                }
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
    public Task Fix_case_insensitive_tab_style_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("TaB")
            .WithIndentSize(2)
            .VerifyAsync(
                """
                abstract class C
                {
                	↓public abstract ref
                    readonly
                    int M();↑
                }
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
    public Task Fix_invalid_style_and_overflowing_size_fall_back_to_four_spaces()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

        test.TestState.AnalyzerConfigFiles.Add(
            (
                "/0/.editorconfig",
                """
                root = true
                [*.cs]
                indent_style = invalid
                indent_size = 4294967296
                max_line_length = unset
                """
            )
        );

        return test.VerifyAsync(
            """
            abstract class C
            {
                ↓public abstract ref
            	readonly
              int M();↑
            }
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
    }

    [Test]
    public Task Fix_tab_numeric_size_falls_back_to_four_visual_columns()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

        test.TestState.AnalyzerConfigFiles.Add(
            (
                "/0/.editorconfig",
                """
                root = true
                [*.cs]
                indent_style = tab
                indent_size = tab
                """
            )
        );

        return test.VerifyAsync(
            """
            abstract class C
            {
            	↓public abstract ref
              /* first
            	 nested */ readonly
              /* second
            	 nested */ int M();↑
            }
            """,
            """
            abstract class C
            {
            	public abstract ref
            		/* first
            		   nested */
            		readonly
            		/* second
            		   nested */
            		int M();
            }
            """
        );
    }

    [Test]
    public Task Fix_zero_size_falls_back_to_four_spaces()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

        test.TestState.AnalyzerConfigFiles.Add(
            (
                "/0/.editorconfig",
                """
                root = true
                [*.cs]
                indent_size = 0
                """
            )
        );

        return test.VerifyAsync(
            """
            abstract class C
            {
                ↓public abstract ref
              readonly
              int M();↑
            }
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
    }

    [Test]
    public Task Fix_existing_owned_endings_to_lf_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "abstract class C\r\n{\r\n    ↓public abstract ref\r\n        readonly\r        int M();↑\r\n}",
                "abstract class C\r\n{\r\n    public abstract ref\n        readonly\n        int M();\r\n}"
            );

    [Test]
    public Task Fix_existing_owned_endings_to_crlf_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "abstract class C\n{\n    ↓public abstract ref\n        readonly\r        int M();↑\n}",
                "abstract class C\n{\n    public abstract ref\r\n        readonly\r\n        int M();\n}"
            );

    [Test]
    public Task Fix_existing_owned_endings_to_cr_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "abstract class C\n{\n    ↓public abstract ref\n        readonly\r\n        int M();↑\n}",
                "abstract class C\n{\n    public abstract ref\r        readonly\r        int M();\n}"
            );

    [Test]
    public Task Fix_introduced_owned_endings_to_lf_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "abstract class C\r\n{\r\n    ↓public abstract ref /* first\rkeep */ readonly /* second\r\nkeep */ int M();↑\r\n}",
                "abstract class C\r\n{\r\n    public abstract ref /* first\rkeep */\n        readonly /* second\r\nkeep */\n        int M();\r\n}"
            );

    [Test]
    public Task Fix_introduced_owned_endings_to_crlf_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "abstract class C\n{\n    ↓public abstract ref /* first\rkeep */ readonly /* second\nkeep */ int M();↑\n}",
                "abstract class C\n{\n    public abstract ref /* first\rkeep */\r\n        readonly /* second\nkeep */\r\n        int M();\n}"
            );

    [Test]
    public Task Fix_introduced_owned_endings_to_cr_at_both_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "abstract class C\n{\n    ↓public abstract ref /* first\r\nkeep */ readonly /* second\nkeep */ int M();↑\n}",
                "abstract class C\n{\n    public abstract ref /* first\r\nkeep */\r        readonly /* second\nkeep */\r        int M();\n}"
            );

    [Test]
    public Task No_diagnostic_for_canonical_lf_owned_endings_with_crlf_exterior() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "abstract class C\r\n{\r\n    public abstract ref\n        readonly\n        int M();\r\n}"
            );

    [Test]
    public Task No_diagnostic_for_canonical_crlf_owned_endings_with_lf_exterior() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "abstract class C\n{\n    public abstract ref\r\n        readonly\r\n        int M();\n}"
            );

    [Test]
    public Task No_diagnostic_for_canonical_cr_owned_endings_with_lf_exterior() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "abstract class C\n{\n    public abstract ref\r        readonly\r        int M();\n}"
            );

    [Test]
    public Task Fix_infers_lf_for_introduced_endings_and_preserves_existing_cr() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "abstract class C\n{\r    ↓public abstract ref /* first\rkeep */ readonly\rint M();↑\r}",
                "abstract class C\n{\r    public abstract ref /* first\rkeep */\n        readonly\r        int M();\r}"
            );

    [Test]
    public Task Fix_infers_crlf_for_introduced_endings_and_preserves_existing_lf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "abstract class C\r\n{\n    ↓public abstract ref /* first\rkeep */ readonly\nint M();↑\n}",
                "abstract class C\r\n{\n    public abstract ref /* first\rkeep */\r\n        readonly\n        int M();\n}"
            );

    [Test]
    public Task Fix_infers_cr_for_introduced_endings_and_preserves_existing_crlf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "abstract class C\r{\n    ↓public abstract ref /* first\nkeep */ readonly\r\nint M();↑\n}",
                "abstract class C\r{\n    public abstract ref /* first\nkeep */\r        readonly\r\n        int M();\n}"
            );

    [Test]
    public Task Fix_infers_lf_before_type_and_preserves_existing_cr_after_ref() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "abstract class C\n{\r    ↓public abstract ref\rreadonly /* second\rkeep */ int M();↑\r}",
                "abstract class C\n{\r    public abstract ref\r        readonly /* second\rkeep */\n        int M();\r}"
            );

    [Test]
    public Task Fix_infers_crlf_before_type_and_preserves_existing_lf_after_ref() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "abstract class C\r\n{\n    ↓public abstract ref\nreadonly /* second\rkeep */ int M();↑\n}",
                "abstract class C\r\n{\n    public abstract ref\n        readonly /* second\rkeep */\r\n        int M();\n}"
            );

    [Test]
    public Task Fix_infers_cr_before_type_and_preserves_existing_crlf_after_ref() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "abstract class C\r{\n    ↓public abstract ref\r\nreadonly /* second\nkeep */ int M();↑\n}",
                "abstract class C\r{\n    public abstract ref\r\n        readonly /* second\nkeep */\r        int M();\n}"
            );

    [Test]
    public Task Fix_invalid_eol_setting_infers_first_ending_without_normalizing_existing_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "abstract class C\r\n{\n    ↓public abstract ref /* first\rkeep */ readonly\nint M();↑\n}",
                "abstract class C\r\n{\n    public abstract ref /* first\rkeep */\r\n        readonly\n        int M();\n}"
            );

    [Test]
    public Task No_diagnostic_for_unconfigured_mixed_owned_endings() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            "abstract class C\r\n{\n    public abstract ref\r        readonly\n        int M();\n}"
        );

    // Ref types have no internal width fallback; these bodyless hosts exclude parent width movement.
    [Test]
    public Task No_diagnostic_for_ref_readonly_line_at_limit_minus_one() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                abstract class C
                {
                    public abstract ref readonly int M();
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_ref_readonly_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(41)
            .VerifyAsync(
                """
                abstract class C
                {
                    public abstract ref readonly int M();
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_ref_readonly_line_at_limit_plus_one() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                abstract class C
                {
                    public abstract ref readonly int M();
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_ref_line_at_limit_minus_one() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(33)
            .VerifyAsync(
                """
                abstract class C
                {
                    public abstract ref int M();
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_ref_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                abstract class C
                {
                    public abstract ref int M();
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_ref_line_at_limit_plus_one() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(31)
            .VerifyAsync(
                """
                abstract class C
                {
                    public abstract ref int M();
                }
                """
            );

    [Test]
    public Task Fix_normalized_indentation_exceeds_limit_without_splitting_inline_keyword_type_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                abstract class C
                {
                    ↓public abstract ref
                    readonly int M();↑
                }
                """,
                """
                abstract class C
                {
                    public abstract ref
                        readonly int M();
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_default_tab_width_exceeding_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                abstract class C
                {
                	public abstract ref readonly int M();
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_custom_tab_width_exceeding_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(39)
            .VerifyAsync(
                """
                abstract class C
                {
                	public abstract ref readonly int M();
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_mixed_indentation_and_nonindent_tabs_at_default_width_limit_plus_one() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                abstract class C
                {
                 	 public abstract ref	readonly int M();
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_mixed_indentation_and_nonindent_tabs_at_custom_width_limit_plus_one() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentSize(3)
            .WithMaxLineLength(43)
            .VerifyAsync(
                """
                abstract class C
                {
                 	 public abstract ref	readonly int M();
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_full_line_prefix_suffix_and_utf16_width_at_limit_plus_one() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(62)
            .VerifyAsync(
                """
                abstract class C
                {
                    public abstract ref readonly int MethodName(); // 😀 suffix
                }
                """
            );

    [Test]
    public Task No_diagnostic_after_all_ref_type_width_fallbacks_are_exhausted() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(1)
            .VerifyAsync(
                """
                abstract class C
                {
                    public abstract ref readonly int UnavoidablyLongDeclarationName();
                    public abstract ref int AlsoUnavoidablyLongDeclarationName();
                }
                """
            );
}

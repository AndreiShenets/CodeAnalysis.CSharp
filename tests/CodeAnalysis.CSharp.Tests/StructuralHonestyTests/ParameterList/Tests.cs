using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using NSubstitute;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ParameterList;

public class Tests
{
    [Test]
    public Task Fix_lambda_list_and_block_compose_with_direct_statement_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() { System.Action<int> action = (
                int value
                ) => { System.Console.WriteLine(value); }; }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Action<int> action = (
                            int value
                        ) => {
                            System.Console.WriteLine(value);
                        };
                    }
                }
                """
            );

    [Test]
    public Task Fix_attributed_local_function_list_composes_with_block_internals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() { [System.Obsolete] void Local(
                int value
                ) { System.Console.WriteLine(value); } }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        [System.Obsolete] void Local(
                            int value
                        ) {
                            System.Console.WriteLine(value);
                        }
                    }
                }
                """
            );

    [Test]
    public Task Diagnostic_for_independent_list_below_continued_semicolon_only_method_name() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            abstract class C
            {
                ↓public abstract
                    void M(
                    int value
                );↑
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_independent_list_below_continued_semicolon_only_method_name() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            abstract class C
            {
                public abstract
                    void M(
                        int value
                    );
            }
            """
        );

    [Test]
    public Task Fix_preserves_attribute_ref_type_default_literal_interiors_and_parent_owned_edges() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    /* parent */ delegate void D  ↓(
                [System.Runtime.InteropServices.In] ref
                 int first,
                string second = @"first

                 last"
                      )↑  /* exterior
                 unchanged */ ;
                }
                """,
                """
                class C
                {
                    /* parent */ delegate void D  (
                        [System.Runtime.InteropServices.In] ref
                 int first,
                        string second = @"first

                 last"
                    )  /* exterior
                 unchanged */ ;
                }
                """
            );

    [Test]
    public Task Fix_operator_list_uses_inline_operator_token_on_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    public
                 static C operator +↓(
                C first,
                C second
                )↑ => first;
                }
                """,
                """
                class C
                {
                    public
                 static C operator +(
                            C first,
                            C second
                        ) => first;
                }
                """
            );

    [Test]
    public Task Fix_attached_list_uses_multiline_type_parameter_start_not_closing_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T,
                U>(
                int value
                )
                    { }↑
                }
                """,
                """
                class C
                {
                    void M<T,
                U>(
                        int value
                    )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_local_function_list_shares_detached_type_parameter_start_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {
                        void Local
                            <T,
                U>(
                int value
                ) { }
                        Local<int, int>(0);
                    }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        void Local
                            <T,
                U>(
                                int value
                            ) { }
                        Local<int, int>(0);
                    }
                }
                """
            );

    [Test]
    public Task Fix_named_declaration_lists_share_detached_type_parameter_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                delegate void D
                    <T>↓(
                int value
                )↑;
                record R
                    <T>↓(
                int Value
                )↑;
                """,
                """
                delegate void D
                    <T>(
                        int value
                    );
                record R
                    <T>(
                        int Value
                    );
                """
            );

    [Test]
    public Task Fix_constructor_list_shares_continued_identifier_level_without_parent_changes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    public
                 C↓(
                int value
                )↑ { }
                }
                """,
                """
                class C
                {
                    public
                 C(
                            int value
                        ) { }
                }
                """
            );

    [Test]
    public Task Fix_operator_list_shares_continued_operator_token_level_without_parent_changes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    public static C operator
                 +↓(
                C first,
                C second
                )↑ => first;
                }
                """,
                """
                class C
                {
                    public static C operator
                 +(
                            C first,
                            C second
                        ) => first;
                }
                """
            );

    [Test]
    public Task Fix_conversion_list_shares_continued_type_start_level_without_parent_changes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    public static explicit operator
                 int↓(
                C value
                )↑ => 0;
                }
                """,
                """
                class C
                {
                    public static explicit operator
                 int(
                            C value
                        ) => 0;
                }
                """
            );

    [Test]
    public Task Fix_attached_list_shares_detached_type_parameter_component_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M
                        <T>(
                int value
                )
                    { }↑
                }
                """,
                """
                class C
                {
                    void M
                        <T>(
                            int value
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_parent_header_and_attached_list_render_whole_levels_with_custom_tabs() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                class C
                {
                  ↓public
                   void M(
                 int value
                  )
                 { }↑
                }
                """,
                """
                class C
                {
                	public
                		void M(
                			int value
                		)
                	{ }
                }
                """
            );

    [Test]
    public Task Fix_explicit_interface_name_split_resolves_attached_list_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                interface I { void M(int value); }
                class C : I
                {
                ↓void I.
                 M(
                int value
                )
                { }↑
                }
                """,
                """
                interface I { void M(int value); }
                class C : I
                {
                    void I.
                        M(
                            int value
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_independent_list_under_continued_semicolon_only_method_uses_parent_context() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                abstract class C
                {
                    ↓public abstract
                        void M(
                        int value
                    );↑
                }
                """,
                """
                abstract class C
                {
                    public abstract
                        void M(
                            int value
                        );
                }
                """
            );

    [Test]
    public Task Fix_successive_header_breaks_share_one_continuation_with_configured_spaces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                class C
                {
                ↓public
                 void
                  M
                   (
                int value
                )
                { }↑
                }
                """,
                """
                class C
                {
                  public
                    void
                    M
                    (
                      int value
                    )
                  { }
                }
                """
            );

    [Test]
    public Task Fix_parent_header_before_attached_list_structural_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                ↓public
                 void M(
                int value
                )
                { }↑
                }
                """,
                """
                class C
                {
                    public
                        void M(
                            int value
                        )
                    { }
                }
                """
            );

    [Test]
    public Task Fix_structural_attached_opener_baseline_preserves_unsupported_parent_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                   delegate void D↓(int first,
                int second)↑;
                }
                """,
                """
                class C
                {
                   delegate void D(
                        int first,
                        int second
                    );
                }
                """
            );

    [Test]
    public Task Fix_mixed_tab_parent_uses_whole_structural_counts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                class C
                {
                	  delegate void D↓(
                 int first,
                 int second
                )↑;
                }
                """,
                """
                class C
                {
                	  delegate void D(
                		int first,
                		int second
                	);
                }
                """
            );

    [Test]
    public Task Fix_detached_irregular_parent_uses_whole_structural_counts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(2)
            .VerifyAsync(
                """
                delegate void D
                   ↓(
                int value
                )↑;
                """,
                """
                delegate void D
                   (
                		int value
                	);
                """
            );

    [Test]
    public Task Fix_equal_visual_comment_indentation_style_preserves_exact_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .VerifyAsync(
                """
                class C
                {
                	delegate void D↓(
                        /* explanation
                 irregular
                	keep interior */
                		int value
                	)↑;
                }
                """,
                """
                class C
                {
                	delegate void D(
                		/* explanation
                 irregular
                	keep interior */
                		int value
                	);
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_structural_tabs_under_irregular_parent_and_preserved_comment_interiors() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                class C
                {
                	  delegate void D(
                		/* entry
                 irregular */
                		int value
                	);
                }
                """
            );

    [Test]
    public Task Fix_empty_directive_only_list_with_first_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                delegate void D↓(

                #if FIRST
                #pragma warning disable CS0618
                #else
                #pragma warning disable CS0612
                #endif

                    )↑;
                """,
                """
                delegate void D(
                #if FIRST
                #pragma warning disable CS0618
                #else
                #pragma warning disable CS0612
                #endif
                );
                """
            );

    [Test]
    public Task Fix_empty_directive_only_list_without_first_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                delegate void D↓(

                #if FIRST
                #pragma warning disable CS0618
                #else
                #pragma warning disable CS0612
                #endif

                    )↑;
                """,
                """
                delegate void D(
                #if FIRST
                #pragma warning disable CS0618
                #else
                #pragma warning disable CS0612
                #endif
                );
                """
            );

    [Test]
    public Task No_diagnostic_for_generated_parameter_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            // <auto-generated/>
            delegate void D(
            int first, int second);
            """
        );

    [Test]
    public Task Fix_normalized_indentation_width_is_measured_before_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    delegate void D↓(
                            int value
                            )↑;
                }
                """,
                """
                class C
                {
                    delegate void D(
                        int value
                    );
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_independent_list_under_unformatted_parent_header() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate
             void
              D(int first, int second);
            """
        );

    [Test]
    public Task No_diagnostic_or_fix_for_valid_list_beside_unfinished_sibling()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.CompilerDiagnostics = CompilerDiagnostics.None;

        return test.VerifyAsync(
            """
            delegate void D(
            int value);

            class Broken
            {
            """,
            """
            delegate void D(
            int value);

            class Broken
            {
            """
        );
    }

    [Test]
    public async Task Root_fix_preserves_valid_list_beside_unfinished_sibling()
    {
        SyntaxNode root =
            CSharpSyntaxTree.ParseText(
                """
                delegate void D(
                int value);

                class Broken
                {
                """
            ).GetRoot();

        SyntaxNode? result = root.Fix(Substitute.For<AnalyzerConfigOptions>(), CancellationToken.None);

        await Assert.That(result!.ToFullString()).IsEqualTo(
            """
            delegate void D(
            int value);

            class Broken
            {
            """
        );
    }

    [Test]
    public Task No_diagnostic_for_unfinished_parameter_list()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test = StructuralHonestyAnalyzer.CreateTest();
        test.CompilerDiagnostics = CompilerDiagnostics.None;

        return test.VerifyAsync(
            """
            delegate void D(
            int value,
            );
            """
        );
    }

    [Test]
    public Task Fix_directive_bytes_and_terminating_endings_despite_configured_lf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "delegate void D↓(\n\n  #nullable enable  \r\n\n int first,\n \t#pragma warning disable CS0618  \r\n\n int second\n )↑;",
                "delegate void D(\n  #nullable enable  \r\n    int first,\n \t#pragma warning disable CS0618  \r\n    int second\n);"
            );

    [Test]
    public Task Fix_standalone_comment_guards_comma_on_its_own_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                delegate void D↓(
                    int first
                /* separator */ , int second
                )↑;
                """,
                """
                delegate void D(
                    int first
                    /* separator */
                    ,
                    int second
                );
                """
            );

    [Test]
    public Task Fix_positive_comment_delta_preserves_adjacent_sequence_and_blank_interior_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                delegate void D↓(
                /* first */ /* next
                  text	with tab

                 end */ int value
                )↑;
                """,
                """
                delegate void D(
                    /* first */ /* next
                      text	with tab

                     end */
                    int value
                );
                """
            );

    [Test]
    public Task Fix_negative_comment_delta_saturates_at_column_zero() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                delegate void D↓(
                            /* first
                  text
                    end */
                    int value
                )↑;
                """,
                """
                delegate void D(
                    /* first
                text
                end */
                    int value
                );
                """
            );

    [Test]
    public Task Fix_comment_indentation_preserves_mixed_internal_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "delegate void D↓(\n/* first\r\n  text\r end */ int value\n)↑;",
                "delegate void D(\n    /* first\r\n      text\r     end */\n    int value\n);"
            );

    [Test]
    public Task No_diagnostic_for_correct_visual_comment_indent_with_irregular_interior() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate void D(
                /* first
             irregular
            	text */
                int value
            );
            """
        );

    [Test]
    public Task Fix_owned_mixed_endings_and_structural_gaps_at_every_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "delegate void D↓(\r\n\n  \t\rint first\n\n\r\n,\r\n\n  \t\rint second,\n\n\r\nint third\n\n  \t\r)↑;",
                """
                delegate void D(
                    int first
                    ,
                    int second,
                    int third
                );
                """
            );

    [Test]
    public Task Fix_directives_and_disabled_text_with_first_branch_active() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                delegate void D↓(

                #if FIRST

                int first

                #else
                 string   second

                #endif

                    )↑;
                """,
                """
                delegate void D(
                #if FIRST
                    int first
                #else
                 string   second

                #endif
                );
                """
            );

    [Test]
    public Task Fix_directives_and_disabled_text_with_second_branch_active() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                delegate void D↓(

                #if FIRST

                int first

                #else
                 string   second

                #endif

                    )↑;
                """,
                """
                delegate void D(
                #if FIRST

                int first

                #else
                    string   second
                #endif
                );
                """
            );

    [Test]
    public Task No_diagnostic_for_parent_owned_exterior_indentation_and_gaps() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
              delegate void D(
                    int value
                );


               delegate void E(int value);
            }
            """
        );

    [Test]
    public Task Fix_lambda_list_width_includes_enclosing_if_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {
                        System.Func<int, int> f;
                        if (true) f = (int x) => x;
                    }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Func<int, int> f;
                        if (true) f = (
                            int x
                        ) => x;
                    }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_full_line_width_limit_minus_one() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                delegate void D(int x);
                """
            );

    [Test]
    public Task No_diagnostic_for_full_line_width_equal_to_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(23)
            .VerifyAsync(
                """
                delegate void D(int x);
                """
            );

    [Test]
    public Task Fix_full_line_width_limit_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(22)
            .VerifyAsync(
                """
                delegate void D↓(int x)↑;
                """,
                """
                delegate void D(
                    int x
                );
                """
            );

    [Test]
    public Task Fix_width_includes_tabs_outside_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(33)
            .WithIndentSize(8)
            .VerifyAsync(
                """
                delegate void D↓(int	value)↑;
                """,
                """
                delegate void D(
                        int	value
                );
                """
            );

    [Test]
    public Task Fix_width_counts_utf16_code_units() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                delegate void D↓(string value = "😀😀")↑;
                """,
                """
                delegate void D(
                    string value = "😀😀"
                );
                """
            );

    [Test]
    public Task Fix_tabs_and_custom_size_at_owned_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(2)
            .VerifyAsync(
                """
                class C
                {
                	delegate void D↓(
                  int value
                    )↑;
                }
                """,
                """
                class C
                {
                	delegate void D(
                		int value
                	);
                }
                """
            );

    [Test]
    public Task Fix_configured_lf_preserves_parameter_interior_crlf() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "delegate void D↓(\r\n string value = @\"first\r\n last\"\r\n )↑;",
                "delegate void D(\n    string value = @\"first\r\n last\"\n);"
            );

    [Test]
    public Task Fix_configured_crlf_at_owned_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                """
                delegate void D↓(
                 int first, int second
                 )↑;
                """,
                "delegate void D(\r\n    int first,\r\n    int second\r\n);"
            );

    [Test]
    public Task Fix_configured_cr_at_owned_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                """
                delegate void D↓(
                 int first, int second
                 )↑;
                """,
                "delegate void D(\r    int first,\r    int second\r);"
            );

    [Test]
    public Task Fix_inferred_crlf_for_introduced_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                "delegate void D↓(\r\n int first, int second)↑;",
                "delegate void D(\r\n    int first,\r\n    int second\r\n);"
            );

    [Test]
    public Task Fix_invalid_configuration_uses_default_indentation_and_inferred_eol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("invalid")
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "delegate void D↓(\r int first, int second)↑;",
                "delegate void D(\r    int first,\r    int second\r);"
            );

    [Test]
    public Task No_diagnostic_for_unavoidable_parameter_width_after_chopping() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                delegate void D(
                    string deliberatelyLongParameterName
                );
                """
            );

    [Test]
    public Task No_diagnostic_for_delegated_other_list_kinds() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate void D<T,
            U>(int value);
            class C
            {
                int this[int first,
            int second] => 0;
                int[] values = new[] { 1,
            2 };
                int result = System.Math.Max(1,
            2);
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_short_lists_regardless_of_count_and_multiline_parent() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate void D(int a, int b, int c, int d);
            class C
            {
                C(int a, int b)
                {
                }
                ~C(  ) { }
                System.Func<int, int> f = (int x) =>
            x;
                System.Action a = delegate { };
                System.Func<int, int> g = x => x;
            }
            """
        );

    [Test]
    public Task Fix_lists_under_unsupported_declaration_hosts_preserves_parent_layout() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                abstract class C
                {
                    C↓(int first,
                int second)↑ { }
                    ~C↓(

                        )↑ { }
                    ↓public abstract void M(int first,
                int second);↑
                    public static C operator +↓(C first,
                C second)↑ => first;
                    public static explicit operator int↓(C value
                      )↑ => 0;
                }
                """,
                """
                abstract class C
                {
                    C(
                        int first,
                        int second
                    ) { }
                    ~C(
                    ) { }
                    public abstract void M(
                        int first,
                        int second
                    );
                    public static C operator +(
                        C first,
                        C second
                    ) => first;
                    public static explicit operator int(
                        C value
                    ) => 0;
                }
                """
            );

    [Test]
    public Task Fix_local_function_lambda_and_anonymous_method_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {
                        int Local(int first,
                int second) => first;
                        System.Func<int, int, int> f = (int first,
                int second) => first;
                        System.Func<int, int, int> g = delegate(int first,
                int second) { return first; };
                    }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        int Local(
                            int first,
                            int second
                        ) => first;
                        System.Func<int, int, int> f = (
                            int first,
                            int second
                        ) => first;
                        System.Func<int, int, int> g = delegate(
                            int first,
                            int second
                        ) {
                            return first;
                        };
                    }
                }
                """
            );

    [Test]
    public Task Fix_class_struct_and_record_primary_constructor_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C↓(int first,
                int second)↑ { }
                struct S↓(int first,
                int second)↑ { }
                record R↓(int First,
                int Second)↑;
                record struct RS↓(int First,
                int Second)↑;
                """,
                """
                class C(
                    int first,
                    int second
                ) { }
                struct S(
                    int first,
                    int second
                ) { }
                record R(
                    int First,
                    int Second
                );
                record struct RS(
                    int First,
                    int Second
                );
                """
            );

    [Test]
    public Task Fix_extension_block_receiver_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                static class Extensions
                {
                    extension↓(
                string value)↑
                    {
                        public int Length => value.Length;
                    }
                }
                """,
                """
                static class Extensions
                {
                    extension(
                        string value
                    )
                    {
                        public int Length => value.Length;
                    }
                }
                """
            );

    [Test]
    public Task Fix_detached_opener_uses_its_own_line_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                delegate void D
                    ↓(
                int first,
                int second
                )↑;
                """,
                """
                delegate void D
                    (
                        int first,
                        int second
                    );
                """
            );

    [Test]
    public Task Fix_owned_boundaries_preserves_standalone_commas_and_comment_ownership() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                delegate void D↓(/* opener */ int first // first

                , int second,

                // third
                int third /* trailing
                 unchanged */

                    // closer
                    )↑;
                """,
                """
                delegate void D(/* opener */
                    int first // first
                    ,
                    int second,
                    // third
                    int third /* trailing
                 unchanged */
                // closer
                );
                """
            );

    [Test]
    public Task Fix_parameterless_comment_list_preserves_shape_and_inline_empty_spacing() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                delegate void D↓(

                    /* reserved */

                    )↑;
                delegate void E(  /* inline */  );
                delegate void F(  );
                """,
                """
                delegate void D(
                /* reserved */
                );
                delegate void E(  /* inline */  );
                delegate void F(  );
                """
            );

    [Test]
    public Task No_diagnostic_for_empty_lists_exceeding_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(10)
            .VerifyAsync(
                """
                delegate void LongDelegateName(  );
                delegate void AnotherLongDelegateName(
                );
                """
            );

    [Test]
    public Task Fix_parameter_interior_multiline_literal_preserves_bytes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                delegate void D↓(string value = @"first

                  interior", int second = 1)↑;
                """,
                """
                delegate void D(
                    string value = @"first

                  interior",
                    int second = 1
                );
                """
            );

    [Test]
    public Task Fix_full_line_width_with_unavoidable_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                delegate void D↓(int first, int second)↑; // This explanation remains longer than the configured maximum.
                """,
                """
                delegate void D(
                    int first,
                    int second
                ); // This explanation remains longer than the configured maximum.
                """
            );

    [Test]
    public Task Fix_delegate_partial_chopping_and_structural_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                delegate void D↓(

                int first, int second

                    )↑;
                """,
                """
                delegate void D(
                    int first,
                    int second
                );
                """
            );
}

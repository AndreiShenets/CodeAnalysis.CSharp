using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using NSubstitute;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.Block;

public class Tests
{
    [Test]
    public async Task No_diagnostic_for_independent_compact_body_ignores_method_header_width()
    {
        BlockSyntax body =
            CSharpSyntaxTree.ParseFirst<BlockSyntax>(
                """
                class C
                {
                    void M() { /* short */ }
                }
                """
            );

        AnalyzerConfigOptions options = Substitute.For<AnalyzerConfigOptions>();
        options.TryGetValue("max_line_length", out Arg.Any<string?>()).Returns(
            call =>
            {
                call[1] = "20";
                return true;
            }
        );

        await Assert.That(body.Analyze(options, CancellationToken.None)).IsFalse();

        SyntaxNode root = body.SyntaxTree.GetRoot();
        SyntaxNode result = root.ReplaceNode(body, body.Fix(options, CancellationToken.None)!);

        await Assert.That(result.ToFullString()).IsEqualTo(
            """
            class C
            {
                void M() { /* short */ }
            }
            """
        );
    }

    [Test]
    [Skip("Independent block width before parent-owned indentation correction needs specification. Revisit expected output and remove this skip when specified; do not preview method formatting.")]
    public async Task No_diagnostic_for_independent_compact_body_when_structural_indentation_satisfies_width()
    {
        BlockSyntax body =
            CSharpSyntaxTree.ParseFirst<BlockSyntax>(
                """
                class C
                {
                            void M()
                            { /* short */ }
                }
                """
            );

        AnalyzerConfigOptions options = Substitute.For<AnalyzerConfigOptions>();
        options.TryGetValue("max_line_length", out Arg.Any<string?>()).Returns(
            call =>
            {
                call[1] = "20";
                return true;
            }
        );

        await Assert.That(body.Analyze(options, CancellationToken.None)).IsFalse();

        SyntaxNode root = body.SyntaxTree.GetRoot();
        SyntaxNode result = root.ReplaceNode(body, body.Fix(options, CancellationToken.None)!);

        await Assert.That(result.ToFullString()).IsEqualTo(
            """
            class C
            {
                        void M()
                        { /* short */ }
            }
            """
        );
    }

    [Test]
    public async Task No_diagnostic_for_independent_compact_body_ignores_future_method_placement()
    {
        BlockSyntax body =
            CSharpSyntaxTree.ParseFirst<BlockSyntax>(
                """
                class C
                {
                    class Nested
                    {
                void M() { /* short */ }
                    }
                }
                """
            );

        AnalyzerConfigOptions options = Substitute.For<AnalyzerConfigOptions>();
        options.TryGetValue("max_line_length", out Arg.Any<string?>()).Returns(
            call =>
            {
                call[1] = "20";
                return true;
            }
        );

        await Assert.That(body.Analyze(options, CancellationToken.None)).IsFalse();

        SyntaxNode root = body.SyntaxTree.GetRoot();
        SyntaxNode result = root.ReplaceNode(body, body.Fix(options, CancellationToken.None)!);

        await Assert.That(result.ToFullString()).IsEqualTo(
            """
            class C
            {
                class Nested
                {
            void M() { /* short */ }
                }
            }
            """
        );
    }

    [Test]
    public Task Fix_compact_body_uses_nested_structural_baseline_after_method_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    class Nested
                    {
                ↓void M() { /* short */ }↑
                    }
                }
                """,
                """
                class C
                {
                    class Nested
                    {
                        void M()
                        { /* short */
                        }
                    }
                }
                """
            );

    [Test]
    public Task Fix_method_relocation_does_not_expand_block_for_following_member_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() { /* short */ }↑ int LongFieldName;
                }
                """,
                """
                class C
                {
                    void M()
                    { /* short */ } int LongFieldName;
                }
                """
            );

    [Test]
    public Task Fix_preserves_statement_group_gaps_around_directive_sections() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {
                System.Console.WriteLine(1);

                #region Group


                // explanation

                System.Console.WriteLine(2);

                #endregion

                return;
                    }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Console.WriteLine(1);

                #region Group


                        // explanation

                        System.Console.WriteLine(2);

                #endregion

                        return;
                    }
                }
                """
            );

    [Test]
    public Task Fix_deindents_mixed_tab_comment_prefixes_preserving_internal_blank_lines_and_eols() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "class C\n{\n    ↓void M()\n    {\n\t\t    /* first\r\n\t nested\r\n \t\r\n zero\r\n\t\tlast */\n    }↑\n}",
                "class C\n{\n    void M()\n    {\n        /* first\r\n nested\r\n \t\r\nzero\r\n    last */\n    }\n}"
            );

    [Test]
    public Task No_diagnostic_for_generated_method_body() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            // <auto-generated/>
            class C
            {
                void M() { return; }
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_unfinished_body()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test = StructuralHonestyAnalyzer.CreateTest();
        test.CompilerDiagnostics = CompilerDiagnostics.None;

        return test.VerifyAsync(
            """
            class C
            {
                void M() { return;
            """
        );
    }

    [Test]
    public Task No_diagnostic_for_invalid_attributed_method_body()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test = StructuralHonestyAnalyzer.CreateTest();
        test.CompilerDiagnostics = CompilerDiagnostics.None;

        return test.VerifyAsync(
            """
            class C
            {
                void M() [System.Obsolete] { return; }
            }
            """
        );
    }

    [Test]
    public Task Fix_multiline_direct_nested_block_normalizes_owned_endings_preserving_comment_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "class C\n{\n    ↓void M() { {\r System.Console.WriteLine(1); /* inner\nexact */\r\n  } }↑\n}",
                "class C\n{\n    void M()\r\n    {\r\n        {\r\n            System.Console.WriteLine(1); /* inner\nexact */\r\n        }\r\n    }\n}"
            );

    [Test]
    public Task Fix_invalid_indentation_configuration_uses_default_block_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("invalid")
            .WithEndOfLine("invalid")
            .VerifyAsync(
                "class C\r\n{\r\n    ↓void M() { return; }↑\r\n}",
                "class C\r\n{\r\n    void M()\r\n    {\r\n        return;\r\n    }\r\n}"
            );

    [Test]
    public Task No_diagnostic_for_preserved_mixed_owned_endings_without_configuration() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            "class C\r\n{\n    void M()\r    {\n        System.Console.WriteLine(1);\r\n\r        return;\r    }\n}"
        );

    [Test]
    public Task Fix_comment_only_body_with_single_line_opener_and_closer_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() { // opener

                // closer

                }↑ /* exterior
                 unchanged */
                }
                """,
                """
                class C
                {
                    void M()
                    { // opener
                        // closer
                    } /* exterior
                 unchanged */
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_stable_unavoidably_overlong_comment_line() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    { /* 123456789012345678901234567890 */
                    }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_comment_only_utf16_width_at_equality() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(18)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {  /* 😀 */  }
                }
                """
            );

    [Test]
    public Task No_diagnostic_for_comment_only_tab_width_at_equality() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(18)
            .VerifyAsync(
                """
                class C
                {
                	void M()
                	{	/*	x */ }
                }
                """
            );

    [Test]
    public Task Fix_compact_comment_width_counts_default_tab_width_in_space_mode() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {	/*	x */ }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {	/*	x */
                    }
                }
                """
            );

    [Test]
    public Task Diagnostic_for_independent_statement_and_closing_brace_indentation() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                ↓void M()
                {
            return;
             }↑
            }
            """
        );

    [Test]
    public Task No_diagnostic_for_canonical_statement_grouping_and_compact_empty_shapes() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Console.WriteLine(1);

                    // next


                    System.Console.WriteLine(2);
                    // end
                }
                void N() {}
                void P() { }
                void Q()
                {
                }
            }
            """
        );

    [Test]
    public Task Fix_uniform_statement_starts_composes_nested_blocks_preserving_embedded_statement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() { goto label; label: System.Console.WriteLine(1); ; { System.Console.WriteLine(2); }
                [System.Obsolete] void Local() { System.Console.WriteLine(3); }
                if (false)
                  System.Console.WriteLine(4); }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        goto label;
                        label: System.Console.WriteLine(1);
                        ;
                        {
                            System.Console.WriteLine(2);
                        }
                        [System.Obsolete] void Local() {
                            System.Console.WriteLine(3);
                        }
                        if (false)
                  System.Console.WriteLine(4);
                    }
                }
                """
            );

    [Test]
    public Task Fix_empty_statement_makes_body_nonempty() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() { ; }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        ;
                    }
                }
                """
            );

    [Test]
    public Task Fix_comment_ownership_and_adjacent_sequences_at_all_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() {  /* opener
                 exact */ // attached

                /* leading
                 shift */ /* adjacent
                  shift */ System.Console.WriteLine(1);  /* trailing
                 exact */

                // next

                /* group */ System.Console.WriteLine(2); // last

                /* end
                  shift */ // adjacent

                    }↑ // exterior
                }
                """,
                """
                class C
                {
                    void M()
                    {  /* opener
                 exact */ // attached
                        /* leading
                         shift */ /* adjacent
                          shift */
                        System.Console.WriteLine(1);  /* trailing
                 exact */

                        // next

                        /* group */
                        System.Console.WriteLine(2); // last
                        /* end
                          shift */ // adjacent
                    } // exterior
                }
                """
            );

    [Test]
    public Task Fix_closing_comment_deindentation_saturates_at_column_zero() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {
                            /* first
                 zero
                              aligned */ }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        /* first
                zero
                          aligned */
                    }
                }
                """
            );

    [Test]
    public Task Fix_multiline_empty_shape_removes_whitespace_only_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {
                 	
                	 
                 }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                    }
                }
                """
            );

    [Test]
    public Task Fix_preserves_whitespace_content_of_statement_group_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {
                System.Console.WriteLine(1);
                 	
                	 
                // group
                  
                return;
                }↑
                }
                """,
                "class C\n{\n    void M()\r\n    {\r\n        System.Console.WriteLine(1);\r\n \t\r\n\t \r\n        // group\r\n  \r\n        return;\r\n    }\n}"
            );

    [Test]
    public Task Fix_tabs_with_custom_size_and_comment_space_remainders() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {
                 /* first
                   text	inside */ return;
                    }↑
                }
                """,
                """
                class C
                {
                	void M()
                	{
                		/* first
                		  text	inside */
                		return;
                	}
                }
                """
            );

    [Test]
    public Task Fix_equal_length_wrong_indentation_style_preserves_unchanged_visual_comment_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(1)
            .VerifyAsync(
                """
                class C
                {
                 ↓void M()
                 {
                  /* same
                   exact */
                  return;
                 }↑
                }
                """,
                """
                class C
                {
                	void M()
                	{
                		/* same
                   exact */
                		return;
                	}
                }
                """
            );

    [Test]
    public Task Fix_owned_eols_preserves_comment_and_statement_internal_mixed_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                "class C\n{\n    ↓void M()\n    {\n/* first\r\n text\r \t\n last */\nSystem.Console.WriteLine(\r\n  @\"literal\nexact\");\n}↑\n}",
                "class C\n{\n    void M()\r    {\r        /* first\r\n         text\r \t\n         last */\r        System.Console.WriteLine(\r\n  @\"literal\nexact\");\r    }\n}"
            );

    [Test]
    public Task Fix_directive_prefix_suffix_and_eols_remain_exact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "class C\n{\n    ↓void M()\r\n    {\r\n\r\n \t#region Work  \r\n\r\n  #pragma warning disable CS0162 \r\n #nullable enable  \rreturn;\r\n\r\n \t#endregion \r\n\r\n }↑\n}",
                "class C\n{\n    void M()\n    {\n \t#region Work  \r\n\n  #pragma warning disable CS0162 \r\n #nullable enable  \r        return;\n\n \t#endregion \r\n    }\n}"
            );

    [Test]
    public Task Fix_empty_body_preserves_only_between_directive_partitions() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {

                #region Empty

                // retained

                #endregion

                    }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                #region Empty

                        // retained

                #endregion
                    }
                }
                """
            );

    [Test]
    public Task Fix_other_block_hosts_and_nested_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    C() ↓{ System.Console.WriteLine(0); }↑
                    int P { get ↓{ return 0; }↑ }
                    ↓void M()
                    {
                        { System.Console.WriteLine(1); }
                        if (true) { System.Console.WriteLine(2); }
                        void Local() { System.Console.WriteLine(3); }
                        System.Action action = () => { System.Console.WriteLine(4); };
                        System.Action other = delegate { System.Console.WriteLine(5); };
                    }↑
                }
                """,
                """
                class C
                {
                    C() {
                        System.Console.WriteLine(0);
                    }
                    int P { get {
                        return 0;
                    } }
                    void M()
                    {
                        {
                            System.Console.WriteLine(1);
                        }
                        if (true) {
                            System.Console.WriteLine(2);
                        }
                        void Local() {
                            System.Console.WriteLine(3);
                        }
                        System.Action action = () => {
                            System.Console.WriteLine(4);
                        };
                        System.Action other = delegate {
                            System.Console.WriteLine(5);
                        };
                    }
                }
                """
            );

    [Test]
    public Task Fix_supported_local_function_list_and_blocks_through_unsupported_host() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() { { void Local(
                int value
                ) { System.Console.WriteLine(value); } Local(1); } }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        {
                            void Local(
                                int value
                            ) {
                                System.Console.WriteLine(value);
                            }
                            Local(1);
                        }
                    }
                }
                """
            );

    [Test]
    public Task No_diagnostic_comment_only_line_at_limit_minus_one() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    { /* 12345678901234567890 */ }
                }
                """
            );

    [Test]
    public Task No_diagnostic_comment_only_line_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    { /* 12345678901234567890 */ }
                }
                """
            );

    [Test]
    public Task Fix_comment_only_line_at_limit_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(33)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    { /* 12345678901234567890 */ }↑
                }
                """,
                """
                class C
                {
                    void M()
                    { /* 12345678901234567890 */
                    }
                }
                """
            );

    [Test]
    public Task Fix_comment_only_unavoidable_width_preserves_multiple_comments_and_suffix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() {  /* 123456789012345678901234567890 */  /* second */ }↑ // suffix
                }
                """,
                """
                class C
                {
                    void M()
                    {  /* 123456789012345678901234567890 */  /* second */
                    } // suffix
                }
                """
            );

    [Test]
    public Task Fix_comment_only_width_includes_trailing_suffix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    { /* short */ }↑ // suffix
                }
                """,
                """
                class C
                {
                    void M()
                    { /* short */
                    } // suffix
                }
                """
            );

    [Test]
    public Task Fix_comment_only_width_counts_utf16_and_preserved_spaces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(17)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {  /* 😀 */  }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {  /* 😀 */
                    }
                }
                """
            );

    [Test]
    public Task Fix_comment_only_width_counts_tabs_inside_and_outside_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .WithMaxLineLength(17)
            .VerifyAsync(
                """
                class C
                {
                	↓void M()
                	{	/*	x */ }↑
                }
                """,
                """
                class C
                {
                	void M()
                	{	/*	x */
                	}
                }
                """
            );

    [Test]
    public Task Fix_normalized_indentation_can_remove_comment_only_width_trigger() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                                { /* short */ }↑
                }
                """,
                """
                class C
                {
                    void M()
                    { /* short */ }
                }
                """
            );

    [Test]
    public Task Fix_normalized_indentation_can_require_comment_only_width_expansion() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                { /* short */ }↑
                }
                """,
                """
                class C
                {
                    void M()
                    { /* short */
                    }
                }
                """
            );

    [Test]
    public Task Fix_overlong_comment_only_body_after_method_relocation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() { /* 12345678901234567890 */ }↑
                }
                """,
                """
                class C
                {
                    void M()
                    { /* 12345678901234567890 */
                    }
                }
                """
            );

    [Test]
    public Task Fix_directives_partition_brace_gaps_from_region_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {

                #region Work

                return;

                #endregion

                    }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                #region Work

                        return;

                #endregion
                    }
                }
                """
            );

    [Test]
    public Task Fix_preserves_statement_grouping_while_removing_brace_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    {

                // first

                System.Console.WriteLine(1);


                // next

                System.Console.WriteLine(2);

                // end

                    }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        // first
                        System.Console.WriteLine(1);


                        // next

                        System.Console.WriteLine(2);
                        // end
                    }
                }
                """
            );

    [Test]
    public Task Fix_statement_on_opening_brace_line_with_separate_closer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M()
                    { return; // explanation
                    }↑
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        return; // explanation
                    }
                }
                """
            );
}

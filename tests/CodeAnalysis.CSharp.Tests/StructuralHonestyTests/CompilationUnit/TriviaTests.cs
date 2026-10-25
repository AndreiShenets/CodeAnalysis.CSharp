using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.CompilationUnit;

public partial class TriviaTests
{
    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.BetweenEntries | Boundary.BetweenSections,
        Gaps = Gap.NoBlankLines
    )]
    public Task No_diagnostic_for_zero_blank_lines_at_all_root_sections()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test = StructuralHonestyAnalyzer.CreateTest();

        test.TestState.AdditionalReferences.Add(
            MetadataReference.CreateFromFile(
                typeof(StructuralHonestyAnalyzer).Assembly.Location,
                MetadataReferenceProperties.Assembly.WithAliases(["First", "Second"])
            )
        );

        return test.VerifyAsync(
            """
            extern alias First;
            extern alias Second;
            using System;
            using System.Collections.Generic;
            [assembly: System.CLSCompliant(true)] class A { }
            class B { }
            """
        );
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries | Boundary.BetweenSections | Boundary.EndOfFile,
        Gaps = Gap.SingleBlankLine
    )]
    public Task No_diagnostic_for_one_blank_line_at_all_root_sections_and_file_edges()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test = StructuralHonestyAnalyzer.CreateTest();

        test.TestState.AdditionalReferences.Add(
            MetadataReference.CreateFromFile(
                typeof(StructuralHonestyAnalyzer).Assembly.Location,
                MetadataReferenceProperties.Assembly.WithAliases(["First", "Second"])
            )
        );

        return test.VerifyAsync(
            """

            extern alias First;

            extern alias Second;

            using System;

            using System.Collections.Generic;

            [assembly: System.CLSCompliant(true)] class A { }

            class B { }


            """
        );
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries | Boundary.BetweenSections | Boundary.EndOfFile,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_preserves_multiple_blank_lines_at_all_root_sections_and_file_edges()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

        test.TestState.AdditionalReferences.Add(
            MetadataReference.CreateFromFile(
                typeof(StructuralHonestyAnalyzer).Assembly.Location,
                MetadataReferenceProperties.Assembly.WithAliases(["First", "Second"])
            )
        );

        return test.VerifyAsync(
            """


                ↓extern alias First;


                extern alias Second;


                using System;


                using System.Collections.Generic;


                [assembly: System.CLSCompliant(true)] class A { }


                class B { }


            ↑
            """,
            """


            extern alias First;


            extern alias Second;


            using System;


            using System.Collections.Generic;


            [assembly: System.CLSCompliant(true)] class A { }


            class B { }



            """
        );
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries | Boundary.BetweenSections | Boundary.EndOfFile,
        Gaps = Gap.WhitespaceOnlyLines
    )]
    public Task Fix_preserves_whitespace_only_lines_at_all_root_sections_and_file_edges()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest().WithFixIterations();

        test.TestState.AdditionalReferences.Add(
            MetadataReference.CreateFromFile(
                typeof(StructuralHonestyAnalyzer).Assembly.Location,
                MetadataReferenceProperties.Assembly.WithAliases(["First", "Second"])
            )
        );

        return test.VerifyAsync(
            """
               	
                ↓extern alias First;
               	
                extern alias Second;
               	
                using System;
               	
                using System.Collections.Generic;
               	
                [assembly: System.CLSCompliant(true)] class A { }
               	
                class B { }
               	
            ↑
            """,
            """
               	
            extern alias First;
               	
            extern alias Second;
               	
            using System;
               	
            using System.Collections.Generic;
               	
            [assembly: System.CLSCompliant(true)] class A { }
               	
            class B { }
               	

            """
        );
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries | Boundary.BetweenSections | Boundary.EndOfFile,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_preserves_file_header_and_boundary_comment_grouping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """

                    // header


                    ↓using System;  // import

                    // next import

                    using System.Collections.Generic;


                    // member

                    class A { }

                    // sibling

                    class B { }


                      // EOF
                ↑
                """,
                """

                // header


                using System;  // import

                // next import

                using System.Collections.Generic;


                // member

                class A { }

                // sibling

                class B { }


                      // EOF

                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenSections,
        Trivia = TriviaKind.BlockComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_leading_inline_block_comment_places_entry_below_without_removing_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                    /* header */ ↓using System;

                    /* member */ class A { }↑
                """,
                """
                /* header */
                using System;

                /* member */
                class A { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenSections,
        Trivia = TriviaKind.BlockComment | TriviaKind.MultilineComment | TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_standalone_multiline_comment_sequences_shift_to_zero_with_saturation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                    /* header */ /* detail
                      text

                   end */ // last

                    ↓using System;

                    /* member
                      text */ /* adjacent
                     text */ class A { }↑
                """,
                """
                /* header */ /* detail
                  text

                end */ // last

                using System;

                /* member
                  text */ /* adjacent
                 text */
                class A { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenSections,
        Trivia = TriviaKind.MultilineComment,
        Gaps = Gap.WhitespaceOnlyLines,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task Fix_standalone_comment_preserves_mixed_internal_endings_blank_lines_and_nonleading_tabs() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "    /* header\r\n\t  first\ttext\r \t\r\n  saturated\n    end */\r\n    ↓using System; class A { }↑",
                "/* header\r\n  first\ttext\r \t\r\nsaturated\nend */\nusing System;\nclass A { }"
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenSections,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task No_diagnostic_for_zero_delta_standalone_comment_interiors() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            /* header
              irregular
            	interior

             end */

            using System;

            /* member
                 untouched */
            class A { }
            """
        );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        IndentStyle = Indentation.Tab,
        IndentSize = 3,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenSections,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task Fix_tab_mode_comment_shifts_visual_columns_and_keeps_space_remainders() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                	/* header
                		 first
                 saturated
                	end */
                	↓using System; class A { }↑
                """,
                """
                /* header
                	 first
                saturated
                end */
                using System;
                class A { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.BetweenEntries | Boundary.BetweenSections,
        Trivia = TriviaKind.LineComment | TriviaKind.BlockComment
    )]
    public Task Fix_trailing_line_and_block_comments_remain_with_preceding_entries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                    ↓using System;  // import

                    using System.Collections.Generic; /* imports */ class A { }  /* member */ class B { }↑
                """,
                """
                using System;  // import

                using System.Collections.Generic; /* imports */
                class A { }  /* member */
                class B { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.BetweenEntries | Boundary.BetweenSections,
        Trivia = TriviaKind.MultilineComment | TriviaKind.BlockComment
    )]
    public Task Fix_trailing_multiline_comment_sequences_preserve_interiors_when_entries_move() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                    ↓using System; /* import
                 exact */ /* next */ class A { } /* member
                  exact */ /* last */ class B { }↑
                """,
                """
                using System; /* import
                 exact */ /* next */
                class A { } /* member
                  exact */ /* last */
                class B { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Boundaries = Boundary.BetweenEntries | Boundary.BetweenSections,
        Trivia = TriviaKind.MultilineComment,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task Fix_explicit_boundary_eol_does_not_normalize_trailing_comment_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "    ↓using System; /* import\r\n exact\rmore */ class A { } /* member\r exact */ class B { }↑",
                "using System; /* import\r\n exact\rmore */\nclass A { } /* member\r exact */\nclass B { }"
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries,
        Trivia = TriviaKind.Documentation
    )]
    public Task Fix_root_placement_preserves_documentation_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                /// <summary>
                ///   Header with irregular XML spacing.
                ///
                /// </summary>
                    ↓class A { }

                /** <summary>
                  Interior stays exact.

                 </summary> */
                    class B { }↑
                """,
                """
                /// <summary>
                ///   Header with irregular XML spacing.
                ///
                /// </summary>
                class A { }

                /** <summary>
                  Interior stays exact.

                 </summary> */
                class B { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries,
        Trivia = TriviaKind.Documentation,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task Fix_explicit_eol_preserves_documentation_internal_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "/// <summary>\r\n///   Exact.\r/// </summary>\r\n    ↓class A { } class B { }↑",
                "/// <summary>\r\n///   Exact.\r/// </summary>\r\nclass A { }\nclass B { }"
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Entry = typeof(GlobalStatementSyntax),
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries | Boundary.ChildInterior,
        Trivia = TriviaKind.Literal
    )]
    public Task Fix_root_placement_preserves_delegated_literal_contents() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .VerifyAsync(
                """"
                    ↓const string text = @"first
                	 second

                 last"; System.Console.WriteLine(text);
                    const string raw = """
                  first

                	second
                """; System.Console.WriteLine(raw);↑
                """",
                """"
                const string text = @"first
                	 second

                 last";
                System.Console.WriteLine(text);
                const string raw = """
                  first

                	second
                """;
                System.Console.WriteLine(raw);
                """"
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Entry = typeof(GlobalStatementSyntax),
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries | Boundary.ChildInterior,
        Trivia = TriviaKind.Literal,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task Fix_explicit_eol_preserves_delegated_literal_internal_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .AsConsoleApplication()
            .VerifyAsync(
                "    ↓const string text = @\"first\r\n \tsecond\rlast\"; System.Console.WriteLine(text);\r\n    const string other = \"\\r\\n\"; System.Console.WriteLine(other);\r↑",
                "const string text = @\"first\r\n \tsecond\rlast\";\nSystem.Console.WriteLine(text);\nconst string other = \"\\r\\n\";\nSystem.Console.WriteLine(other);\r"
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Entry = typeof(NamespaceDeclarationSyntax),
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries | Boundary.ChildInterior,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task Fix_root_placement_preserves_delegated_namespace_comment_and_import_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                    ↓namespace First { using System; using System.Collections.Generic;
                  /* delegated
                 exact */
                    enum E { A, B }
                } namespace Second { }↑
                """,
                """
                namespace First { using System; using System.Collections.Generic;
                  /* delegated
                 exact */
                    enum E { A, B }
                }
                namespace Second { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries | Boundary.BetweenSections,
        Trivia = TriviaKind.Directive,
        Gaps = Gap.SingleBlankLine,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task Fix_lf_boundaries_preserve_directive_crlf_and_cr_bytes_and_adjacent_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                " #region Header  \r\n\r\n    ↓using System;\r\n\r\n  #pragma warning disable CS0618  \r\r\n    using System.Collections.Generic;\r\n\r\n #endregion  \r\n\r\n    class A { } class B { }↑",
                " #region Header  \r\n\nusing System;\n\n  #pragma warning disable CS0618  \r \nusing System.Collections.Generic;\n\n #endregion  \r\n\nclass A { }\nclass B { }"
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Entry = typeof(UsingDirectiveSyntax),
        Boundaries = Boundary.FirstEntry,
        Trivia = TriviaKind.Directive,
        Gaps = Gap.WhitespaceOnlyLines,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task Fix_lf_after_cr_directive_keeps_existing_blank_line_whitespace() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                " #pragma warning disable CS0618\r \t\r\n    ↓using System;↑",
                " #pragma warning disable CS0618\r \t\nusing System;"
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Entry = typeof(UsingDirectiveSyntax),
        Boundaries = Boundary.FirstEntry,
        Trivia = TriviaKind.Directive,
        Gaps = Gap.NoBlankLines,
        InputEndOfLine = InputLineEnding.Cr
    )]
    public Task Fix_lf_after_cr_directive_does_not_introduce_absent_blank_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                " #pragma warning disable CS0618\r    ↓using System;↑",
                " #pragma warning disable CS0618\rusing System;"
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Boundaries = Boundary.FirstEntry,
        Trivia = TriviaKind.Documentation,
        Gaps = Gap.SingleBlankLine,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task Fix_lf_after_cr_documentation_preserves_its_terminator_and_blank_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "/// <summary>Documentation.</summary>\r\r\n    ↓class C { }↑",
                "/// <summary>Documentation.</summary>\r \nclass C { }"
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.CrLf,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries | Boundary.BetweenSections,
        Trivia = TriviaKind.Directive,
        Gaps = Gap.SingleBlankLine,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task Fix_crlf_boundaries_preserve_directive_lf_and_cr_bytes_and_adjacent_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                " #region Header  \n\n    ↓using System;\n\n  #pragma warning disable CS0618  \r \t\n    using System.Collections.Generic;\n\n #endregion  \r\n\n    class A { } class B { }↑",
                " #region Header  \n\r\nusing System;\r\n\r\n  #pragma warning disable CS0618  \r \t\r\nusing System.Collections.Generic;\r\n\r\n #endregion  \r\n\r\nclass A { }\r\nclass B { }"
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Cr,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries | Boundary.BetweenSections,
        Trivia = TriviaKind.Directive,
        Gaps = Gap.SingleBlankLine,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task Fix_cr_boundaries_preserve_directive_lf_and_crlf_bytes_and_adjacent_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .VerifyAsync(
                " #region Header  \n\n    ↓using System;\n\n  #pragma warning disable CS0618  \r\n\n    using System.Collections.Generic;\n\n #endregion  \r\n\n    class A { } class B { }↑",
                " #region Header  \n\rusing System;\r\r  #pragma warning disable CS0618  \r\n\rusing System.Collections.Generic;\r\r #endregion  \r\n\rclass A { }\rclass B { }"
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.BetweenEntries | Boundary.BetweenSections,
        Trivia = TriviaKind.Directive | TriviaKind.DisabledText,
        Branch = ConditionalBranch.First
    )]
    public Task Fix_conditional_imports_with_symbol_preserves_disabled_text_and_grouping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                 #if FIRST  

                    ↓using System; using System.Collections.Generic;

                  #else  
                   using System.Text; using System.IO;
                 #endif  

                 #if false
                  this disabled text is not C#;

                 #endif

                    class A { } class B { }↑
                """,
                """
                 #if FIRST  

                using System;
                using System.Collections.Generic;

                  #else  
                   using System.Text; using System.IO;
                 #endif  

                 #if false
                  this disabled text is not C#;

                 #endif

                class A { }
                class B { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.BetweenEntries | Boundary.BetweenSections,
        Trivia = TriviaKind.Directive | TriviaKind.DisabledText,
        Branch = ConditionalBranch.Alternative
    )]
    public Task Fix_conditional_imports_without_symbol_preserves_disabled_text_and_grouping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                 #if FIRST  

                    using System; using System.Collections.Generic;

                  #else  
                   ↓using System.Text; using System.IO;
                 #endif  

                 #if false
                  this disabled text is not C#;

                 #endif

                    class A { } class B { }↑
                """,
                """
                 #if FIRST  

                    using System; using System.Collections.Generic;

                  #else  
                using System.Text;
                using System.IO;
                 #endif  

                 #if false
                  this disabled text is not C#;

                 #endif

                class A { }
                class B { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.BetweenSections | Boundary.EndOfFile,
        Trivia = TriviaKind.Directive | TriviaKind.DisabledText,
        Branch = ConditionalBranch.First
    )]
    public Task No_diagnostic_for_directives_and_disabled_text_around_canonical_entries() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                 #if FIRST  

                using System;

                  #else  
                   disabled text;

                 #endif  

                class A { }

                  #region EOF  

                  // final
                 #endregion  
                """
            );
}

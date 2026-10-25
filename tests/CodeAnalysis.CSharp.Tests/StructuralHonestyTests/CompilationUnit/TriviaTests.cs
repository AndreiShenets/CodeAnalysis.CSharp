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
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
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
        typeof(GlobalStatementSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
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
        typeof(NamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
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

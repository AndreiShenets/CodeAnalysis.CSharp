using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AttributeList;

public partial class TriviaTests
{
    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.WhitespaceOnlyLines,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_structural_gaps_and_whitespace_separated_commas_compact_multiline_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[assembly:

                	
                System.CLSCompliant(true)

                ,


                System.Reflection.AssemblyTitle("")


                ,

                	
                ]↑
                """,
                """
                [assembly:
                    System.CLSCompliant(true),
                    System.Reflection.AssemblyTitle(""),
                ]
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_authored_multiline_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [assembly:
                System.CLSCompliant(true),
                System.Reflection.AssemblyTitle(""),
                System.Reflection.AssemblyDescription("")
            ]
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine,
            ExplicitUniqueAttribute = "Standalone trailing comma and closing-delimiter guard"
        )
    ]
    public Task Fix_trailing_comma_and_closer_comments_use_interior_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[assembly:
                System.Reflection.AssemblyTitle("")

                // trailing comma

                ,

                    // closer

                ]↑
                """,
                """
                [assembly:
                    System.Reflection.AssemblyTitle("")
                    // trailing comma
                    ,
                    // closer
                ]
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task Fix_single_line_opener_comment_stays_with_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[/* opener */ assembly: System.CLSCompliant(true)
                ]↑
                """,
                """
                [/* opener */ assembly:
                    System.CLSCompliant(true)
                ]
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine,
            ExplicitUniqueAttribute = "Opener comment stays above first entry"
        )
    ]
    public Task Fix_opener_line_comment_trims_first_structural_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[  // opener

                assembly: System.Reflection.AssemblyTitle("")]↑
                """,
                """
                [  // opener
                    assembly:
                        System.Reflection.AssemblyTitle("")
                ]
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_target_structural_gaps_and_owned_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[

                // target

                assembly:  /* target */

                // first

                System.CLSCompliant(true)

                    // closer

                ]↑
                """,
                """
                [
                    // target
                    assembly:  /* target */
                        // first
                        System.CLSCompliant(true)
                    // closer
                ]
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_interentry_comments_protect_comma_separation_but_not_blank_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[assembly:

                // first

                System.CLSCompliant(true)  /* entry */

                /* comma */ ,  // comma tail


                /* next */ System.Reflection.AssemblyTitle("") // final

                    /* closer */

                ]↑
                """,
                """
                [assembly:
                    // first
                    System.CLSCompliant(true)  /* entry */
                    /* comma */
                    ,  // comma tail
                    /* next */
                    System.Reflection.AssemblyTitle("") // final
                    /* closer */
                ]
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_multiline_argument_chops_its_list_and_preserves_literal_bytes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[assembly: System.Reflection.AssemblyTitle(
                  @"first
                 literal")]↑
                """,
                """
                [assembly:
                    System.Reflection.AssemblyTitle(
                        @"first
                 literal"
                    )
                ]
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeTargetSpecifierSyntax),
            typeof(AttributeListSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task Fix_comment_before_separated_target_colon_uses_target_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[assembly
                  /* delegated */ : System.CLSCompliant(true)]↑
                """,
                """
                [assembly
                    /* delegated */
                    :
                    System.CLSCompliant(true)
                ]
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment,
            ExplicitUniqueAttribute = "Opener comment detaches target: entries at B+2"
        )
    ]
    public Task Fix_target_after_multiline_opener_comment_keeps_detached_entry_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[ /* opener
                 exact */ assembly: System.CLSCompliant(true)]↑
                """,
                """
                [ /* opener
                 exact */
                    assembly:
                        System.CLSCompliant(true)
                ]
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment,
            ExplicitUniqueAttribute = "Inline target comment: entries at B+1"
        )
    ]
    public Task Fix_inline_target_trailing_comment_preserves_its_exact_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓[assembly: /* target
                 exact */ System.CLSCompliant(true)]↑
                """,
                """
                [assembly: /* target
                 exact */
                    System.CLSCompliant(true)
                ]
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Directive | TriviaKind.DisabledText,
            Branch = ConditionalBranch.First
        )
    ]
    public Task Fix_directives_preserve_active_first_branch_and_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                ↓[assembly:

                #if FIRST

                System.CLSCompliant(true),
                #else
                  System.Reflection.AssemblyTitle(""),
                #endif

                System.Reflection.AssemblyDescription("")

                ]↑
                """,
                """
                [assembly:
                #if FIRST
                    System.CLSCompliant(true),
                #else
                  System.Reflection.AssemblyTitle(""),
                #endif
                    System.Reflection.AssemblyDescription("")
                ]
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Directive | TriviaKind.DisabledText,
            Branch = ConditionalBranch.Alternative
        )
    ]
    public Task Fix_directives_preserve_active_second_branch_and_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓[assembly:

                #if FIRST
                  System.CLSCompliant(true),
                #else

                System.Reflection.AssemblyTitle(""),
                #endif

                System.Reflection.AssemblyDescription("")

                ]↑
                """,
                """
                [assembly:
                #if FIRST
                  System.CLSCompliant(true),
                #else
                    System.Reflection.AssemblyTitle(""),
                #endif
                    System.Reflection.AssemblyDescription("")
                ]
                """
            );
}

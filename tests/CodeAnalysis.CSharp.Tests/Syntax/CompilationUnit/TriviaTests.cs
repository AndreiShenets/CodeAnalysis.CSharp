using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CompilationUnit;

public class TriviaTests
{
    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment | TriviaKind.LineComment,
        Gaps = Gap.MultipleBlankLines,
        FinalNewline = FinalNewline.Absent
    )]
    public Task Fix_root_layout_aligns_eof_comments_preserving_file_edge_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """

                // File header.


                ↓using System; class A { }


                    /* final
                  exact */

                   // last↑
                """,
                """

                // File header.


                using System;

                class A { }


                /* final
                exact */

                // last
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.Directive
    )]
    public Task Fix_warning_directive_keeps_formatting_enabled() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            #warning check
            ↓class C { int X; }↑
            """,
            """
            #warning check
            class C
            {
                int X;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Documentation
    )]
    public Task Fix_indented_file_start_documentation_moves_as_one_block() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
                /// <summary>
                /// Text.
                /// </summary>
                ↓class C { }
            ↑
            """,
            """
            /// <summary>
            /// Text.
            /// </summary>
            class C { }
            """
        );

    // Escaped: an inserted LF directly after a bare CR would read back as one CRLF.
    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task Fix_gap_after_bare_cr_replaces_both_breaks_with_inferred_ending() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            "↓class A { }\n\nclass B { }\rclass C { }\n↑",
            "class A { }\n\nclass B { }\n\nclass C { }\n"
        );
}

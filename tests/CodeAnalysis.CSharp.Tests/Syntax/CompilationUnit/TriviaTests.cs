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

    // Audit #5: a #warning directive is a warning-severity parser diagnostic, not a parse error.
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

    // Escaped: exact line endings are the subject. Audit #12: the configured ending also applies
    // to the final whitespace run.
    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.LineEndingMismatch,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Trivia = TriviaKind.LineComment,
        InputEndOfLine = InputLineEnding.CrLf
    )]
    public Task Fix_configured_line_ending_normalizes_final_line_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓class A { }\r\n// EOF\r\n↑",
                "class A { }\n// EOF\n"
            );
}

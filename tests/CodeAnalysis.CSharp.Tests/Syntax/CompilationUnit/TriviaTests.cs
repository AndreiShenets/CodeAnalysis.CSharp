using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CompilationUnit;

public class TriviaTests
{
    [Test]
    [
        TestArea(
            typeof(CompilationUnitSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia =
                TriviaKind.MultilineComment
                | TriviaKind.LineComment,
            Gaps = Gap.MultipleBlankLines,
            FinalNewline = FinalNewline.Absent
        )
    ]
    public Task Fix_root_layout_aligns_eof_comments_preserving_file_edge_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.Directive
        )
    ]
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
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Documentation
        )
    ]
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

    // Escaped: the directive's own bare CR and the final bare CR are the subject.
#pragma warning disable ASCA0001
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
        Trivia = TriviaKind.Directive,
        InputEndOfLine = InputLineEnding.Cr,
        FinalNewline = FinalNewline.Present
    )]
    public Task Fix_bare_cr_after_final_directive_takes_configured_line_ending() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "#nullable enable\r" +
                "\r" +
                "↓↑",
                "#nullable enable\n" +
                "\n"
            );
#pragma warning restore ASCA0001

    // Escaped: the EM SPACE (\u2003) before the middle /// line is the subject.
#pragma warning disable ASCA0001
    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Documentation
    )]
    public Task Fix_documentation_comment_line_indented_with_em_space_aligns_with_other_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            "↓class C\n" +
            "{\n" +
            "    /// <summary>\n" +
            "\u2003/// x\n" +
            "    /// </summary>\n" +
            "    void M() { }\n" +
            "}↑\n",
            "class C\n" +
            "{\n" +
            "    /// <summary>\n" +
            "    /// x\n" +
            "    /// </summary>\n" +
            "    void M() { }\n" +
            "}\n"
        );
#pragma warning restore ASCA0001
}

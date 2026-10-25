using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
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
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenSections | Boundary.EndOfFile,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_first_entry_preserves_file_header_and_blank_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """

                    // File header.


                    ↓using System;

                    class A { }
                ↑
                """,
                """

                // File header.


                using System;

                class A { }

                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Boundaries = Boundary.FirstEntry | Boundary.EndOfFile,
        InputEndOfLine = InputLineEnding.None,
        FinalNewline = FinalNewline.Absent
    )]
    public Task No_diagnostic_for_empty_file()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test = StructuralHonestyAnalyzer.CreateTest();

        // The markup parser rejects empty input; keep an actual empty document in the framework test.
        test.TestState.Sources.Add(("Empty.cs", ""));

        return test.RunAsync();
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.CrLf,
        Items = ItemCount.Empty,
        Boundaries = Boundary.FirstEntry | Boundary.EndOfFile,
        Gaps = Gap.WhitespaceOnlyLines,
        FinalNewline = FinalNewline.Absent
    )]
    public Task No_diagnostic_for_whitespace_only_file_without_final_newline()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest().WithEndOfLine("crlf");

        test.TestState.Sources.Add(("/0/Whitespace.cs", " \t  "));

        return test.RunAsync();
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
        EndOfLine = LineEnding.Lf,
        Items = ItemCount.Empty,
        Boundaries = Boundary.FirstEntry | Boundary.EndOfFile,
        Gaps = Gap.WhitespaceOnlyLines,
        FinalNewline = FinalNewline.Present
    )]
    public Task No_diagnostic_for_whitespace_only_file_with_final_newline()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest().WithEndOfLine("lf");

        test.TestState.Sources.Add(("/0/Whitespace.cs", " \t\r\n\r  \n"));

        return test.RunAsync();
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
        Items = ItemCount.Empty,
        Boundaries = Boundary.FirstEntry | Boundary.EndOfFile,
        Trivia = TriviaKind.MultilineComment | TriviaKind.LineComment,
        FinalNewline = FinalNewline.Absent
    )]
    public Task No_diagnostic_for_comment_only_file_without_final_newline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
                /* header
                  exact */

                  // final comment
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
        EndOfLine = LineEnding.Lf,
        Items = ItemCount.Empty,
        Boundaries = Boundary.FirstEntry | Boundary.EndOfFile,
        Trivia = TriviaKind.LineComment | TriviaKind.BlockComment,
        FinalNewline = FinalNewline.Present
    )]
    public Task No_diagnostic_for_comment_only_file_with_final_newline() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("lf")
            .VerifyAsync("    // header\r\n\r\n  /* final */\r");

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Boundaries = Boundary.FirstEntry | Boundary.EndOfFile,
        Trivia = TriviaKind.Directive,
        FinalNewline = FinalNewline.Absent
    )]
    public Task No_diagnostic_for_directive_only_file_without_final_newline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
              #pragma warning disable CS0618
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
        EndOfLine = LineEnding.Lf,
        Items = ItemCount.Empty,
        Boundaries = Boundary.FirstEntry | Boundary.EndOfFile,
        Trivia = TriviaKind.Directive,
        FinalNewline = FinalNewline.Present
    )]
    public Task No_diagnostic_for_directive_only_file_with_final_newline() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("lf")
            .VerifyAsync("  #region Header  \r\n\r\n #endregion  \r");

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Boundaries = Boundary.FirstEntry | Boundary.EndOfFile,
        Trivia = TriviaKind.LineComment | TriviaKind.BlockComment | TriviaKind.Directive | TriviaKind.DisabledText
    )]
    public Task No_diagnostic_for_comment_directive_and_disabled_text_only_file() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
                // header

             #if false
                 this is disabled, not compiling C#;

             #endif

                  /* final */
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
        Boundaries = Boundary.BetweenSections | Boundary.EndOfFile,
        Trivia = TriviaKind.MultilineComment | TriviaKind.LineComment,
        FinalNewline = FinalNewline.Absent
    )]
    public Task Fix_preserves_standalone_eof_comments_without_final_newline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓using System; class A { }


                    /* final
                  exact */

                   // last↑
                """,
                """
                using System;
                class A { }


                    /* final
                  exact */

                   // last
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
        Boundaries = Boundary.BetweenSections | Boundary.EndOfFile,
        Trivia = TriviaKind.LineComment,
        FinalNewline = FinalNewline.Present
    )]
    public Task Fix_preserves_standalone_eof_comments_and_final_newline_with_different_configured_eol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "↓using System; class A { }\r\n\r\n  // final\r\n \t\r↑",
                "using System;\nclass A { }\r\n\r\n  // final\r\n \t\r"
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Boundaries = Boundary.BetweenEntries | Boundary.EndOfFile,
        Trivia = TriviaKind.LineComment,
        FinalNewline = FinalNewline.Absent
    )]
    public Task Fix_preserves_trailing_eof_comment_without_final_newline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class A { } class B { }  // final↑
                """,
                """
                class A { }
                class B { }  // final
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
        EndOfLine = LineEnding.CrLf,
        Boundaries = Boundary.BetweenEntries | Boundary.EndOfFile,
        Trivia = TriviaKind.BlockComment,
        FinalNewline = FinalNewline.Present
    )]
    public Task Fix_preserves_trailing_eof_comment_and_final_newline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .VerifyAsync(
                "↓class A { } class B { }  /* final */\n↑",
                "class A { }\r\nclass B { }  /* final */\n"
            );
}

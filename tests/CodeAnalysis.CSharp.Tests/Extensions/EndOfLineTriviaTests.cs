using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public class EndOfLineTriviaTests
{
    [Test]
    [TestArea(
        typeof(EmptyStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.DirectOperation,
        Trigger.LineEndingMismatch,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Gaps = Gap.WhitespaceOnlyLines,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task ReformatBoundaryTrivia_normalizes_to_lf_preserving_blank_line_whitespace() =>
        VerifyAsync(
            "class C { void M() { ;\r\n \t\r        ; } }",
            "class C { void M() { ;\n \t\n        ; } }",
            new FormattingOptions(120, IndentStyle.Space, 4, "lf")
        );

    [Test]
    [TestArea(
        typeof(EmptyStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.DirectOperation,
        Trigger.LineEndingMismatch,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.CrLf,
        Gaps = Gap.SingleBlankLine,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task ReformatBoundaryTrivia_normalizes_existing_endings_to_crlf() =>
        VerifyAsync(
            "class C { void M() { ;\r\n\r        ; } }",
            "class C { void M() { ;\r\n\r\n        ; } }",
            new FormattingOptions(120, IndentStyle.Space, 4, "crlf")
        );

    [Test]
    [TestArea(
        typeof(EmptyStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.DirectOperation,
        Trigger.LineEndingMismatch,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Cr,
        Gaps = Gap.SingleBlankLine,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task ReformatBoundaryTrivia_normalizes_existing_endings_to_cr() =>
        VerifyAsync(
            "class C { void M() { ;\r\n\r        ; } }",
            "class C { void M() { ;\r\r        ; } }",
            new FormattingOptions(120, IndentStyle.Space, 4, "cr")
        );

    [Test]
    [TestArea(
        typeof(EmptyStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.CrLf,
        InputEndOfLine = InputLineEnding.None
    )]
    public Task ReformatBoundaryTrivia_uses_selected_ending_for_an_introduced_break() =>
        VerifyAsync(
            "class C { void M() { ; ; } }",
            "class C { void M() { ;\r\n        ; } }",
            new FormattingOptions(120, IndentStyle.Space, 4, "crlf")
        );

    [Test]
    [TestArea(
        typeof(EmptyStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task ReformatBoundaryTrivia_preserves_mixed_existing_endings_when_inference_is_enabled() =>
        VerifyAsync(
            "class C { void M() { ;\r\n\r        ; } }",
            "class C { void M() { ;\r\n\r        ; } }",
            new FormattingOptions(120, IndentStyle.Space, 4, null),
            changed: false
        );

    [Test]
    [TestArea(
        typeof(EmptyStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.DirectOperation,
        Trigger.LineEndingMismatch,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Trivia = TriviaKind.MultilineComment,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task ReformatBoundaryTrivia_preserves_trailing_comment_internal_endings() =>
        VerifyAsync(
            "class C { void M() { ; /* attached\r\n exact\rmore */\r\n        ; } }",
            "class C { void M() { ; /* attached\r\n exact\rmore */\n        ; } }",
            new FormattingOptions(120, IndentStyle.Space, 4, "lf")
        );

    [Test]
    [TestArea(
        typeof(EmptyStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.DirectOperation,
        Trigger.LineEndingMismatch,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Trivia = TriviaKind.MultilineComment,
        Gaps = Gap.WhitespaceOnlyLines,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task ReformatBoundaryTrivia_shifts_standalone_comment_without_normalizing_its_contents() =>
        VerifyAsync(
            "class C { void M() { ;\r\n            /* header\r\n\t  first\ttext\r \t\r\n  saturated\n            end */\r\n        ; } }",
            "class C { void M() { ;\n        /* header\r\n  first\ttext\r \t\r\nsaturated\n        end */\n        ; } }",
            new FormattingOptions(120, IndentStyle.Space, 4, "lf")
        );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.LineEndingMismatch,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Trivia = TriviaKind.Documentation,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task ReformatBoundaryTrivia_preserves_documentation_internal_endings() =>
        VerifyAsync(
            "class A { }\r\n/// <summary>\r\n///   Exact.\r/// </summary>\r\nclass B { }",
            "class A { }\n/// <summary>\r\n///   Exact.\r/// </summary>\r\nclass B { }",
            new FormattingOptions(120, IndentStyle.Space, 4, "lf"),
            declarations: true
        );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.LineEndingMismatch,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Trivia = TriviaKind.Directive | TriviaKind.DisabledText,
        Gaps = Gap.SingleBlankLine,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task ReformatBoundaryTrivia_preserves_directive_bytes_disabled_text_and_adjacent_gaps() =>
        VerifyAsync(
            "class A { }\r\n #region Header  \r\n\r\n  #pragma warning disable CS0618  \r\r\n #if false\r\n  disabled\rtext\n #endif\r\n #endregion  \r\n\r\nclass B { }",
            "class A { }\n #region Header  \r\n\n  #pragma warning disable CS0618  \r \n #if false\r\n  disabled\rtext\n #endif\r\n #endregion  \r\n\nclass B { }",
            new FormattingOptions(120, IndentStyle.Space, 4, "lf"),
            declarations: true
        );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.LineEndingMismatch,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Trivia = TriviaKind.Directive,
        Gaps = Gap.WhitespaceOnlyLines,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task ReformatBoundaryTrivia_keeps_whitespace_on_blank_line_after_cr_directive() =>
        VerifyAsync(
            "class A { }\r\n #pragma warning disable CS0618\r \t\r\nclass B { }",
            "class A { }\n #pragma warning disable CS0618\r \t\nclass B { }",
            new FormattingOptions(120, IndentStyle.Space, 4, "lf"),
            declarations: true
        );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.LineEndingMismatch,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Trivia = TriviaKind.Directive,
        Gaps = Gap.NoBlankLines,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task ReformatBoundaryTrivia_does_not_add_blank_line_after_cr_directive() =>
        VerifyAsync(
            "class A { }\r\n #pragma warning disable CS0618\rclass B { }",
            "class A { }\n #pragma warning disable CS0618\rclass B { }",
            new FormattingOptions(120, IndentStyle.Space, 4, "lf"),
            declarations: true
        );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.LineEndingMismatch,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Trivia = TriviaKind.Documentation,
        Gaps = Gap.SingleBlankLine,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task ReformatBoundaryTrivia_keeps_cr_documentation_terminator_separate_from_blank_lf_line() =>
        VerifyAsync(
            "class A { }\r\n/// <summary>Documentation.</summary>\r\r\nclass B { }",
            "class A { }\n/// <summary>Documentation.</summary>\r \nclass B { }",
            new FormattingOptions(120, IndentStyle.Space, 4, "lf"),
            declarations: true
        );

    [Test]
    [TestArea(
        typeof(LocalDeclarationStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.DirectOperation,
        Trigger.LineEndingMismatch,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Trivia = TriviaKind.Literal,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task ReformatBoundaryTrivia_preserves_literal_endings_inside_following_child() =>
        VerifyAsync(
            "class C { void M() { ;\r\n        const string text = @\"first\r\n \tsecond\rlast\"; } }",
            "class C { void M() { ;\n        const string text = @\"first\r\n \tsecond\rlast\"; } }",
            new FormattingOptions(120, IndentStyle.Space, 4, "lf")
        );

    private static async Task VerifyAsync(
        string source,
        string expected,
        FormattingOptions options,
        bool changed = true,
        bool declarations = false
    )
    {
        FormatterTestMetadata.ValidateCurrentCase(options, AssertionKind.DirectOperation);
        await CompilationAssertions.VerifyAsync(source);

        (string result, bool actualChanged) = Reformat(source, options, declarations);

        await Assert.That(actualChanged).IsEqualTo(changed);
        await Assert.That(result).IsEqualTo(expected);
        await CompilationAssertions.VerifyAsync(result);

        (string second, bool changedAgain) = Reformat(result, options, declarations);

        await Assert.That(changedAgain).IsFalse();
        await Assert.That(second).IsEqualTo(result);
    }

    private static (string Text, bool Changed) Reformat(string source, FormattingOptions options, bool declarations)
    {
        CompilationUnitSyntax root = CSharpSyntaxTree.ParseText(source).GetCompilationUnitRoot();
        SyntaxToken preceding;
        SyntaxNode following;
        BoundaryLayout layout;

        if (declarations)
        {
            preceding = root.Members[0].GetLastToken();
            following = root.Members[1];
            layout = BoundaryLayout.Grouped(0, true);
        }
        else
        {
            BlockSyntax body = root.DescendantNodes().OfType<MethodDeclarationSyntax>().Single().Body!;
            preceding = body.Statements[0].GetLastToken();
            following = body.Statements[1];
            layout = BoundaryLayout.BetweenStatements(2);
        }

        (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
            preceding.ReformatBoundaryTrivia(
                following,
                layout,
                options,
                options.CreateEndOfLineTrivia(root, CancellationToken.None),
                CancellationToken.None
            );

        string result =
            source[..preceding.Span.End]
            + trailing.ToFullString()
            + leading.ToFullString()
            + source[following.GetFirstToken().Span.Start..];

        return (result, trailingChanged || leadingChanged);
    }
}

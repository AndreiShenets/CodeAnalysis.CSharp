using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

// Focused shared mechanics used by CompilationUnit; unrelated legacy helper cases remain skipped.
public class GroupedBoundaryTests
{
    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        Entry = typeof(UsingDirectiveSyntax),
        Items = ItemCount.Single,
        Boundaries = Boundary.FirstEntry | Boundary.EndOfFile,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.WhitespaceOnlyLines
    )]
    public async Task ReformatBoundaries_file_sentinel_preserves_leading_grouping_and_unselected_eof()
    {
        CompilationUnitSyntax root =
            CSharpSyntaxTree.ParseText("\r\n \t\r\n    // header\r\n\r\n    using System;\r\n\r\n  // EOF\r")
                .GetCompilationUnitRoot();

        FormattingOptions options = new(120, IndentStyle.Space, 4, "lf");
        FormatterTestMetadata.ValidateCurrentCase(options, AssertionKind.DirectOperation);

        (CompilationUnitSyntax result, bool changed) =
            root.ReformatBoundaries(
                [default(SyntaxToken), root.Usings[0]],
                BoundaryLayout.Grouped(0, true),
                options,
                SyntaxFactory.LineFeed,
                CancellationToken.None
            );

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo("\n \t\n// header\n\nusing System;\r\n\r\n  // EOF\r");
        await Assert.That(result.EndOfFileToken.ToFullString()).IsEqualTo(root.EndOfFileToken.ToFullString());
        await Assert.That(result.Usings[0].GetTrailingTrivia().ToFullString())
            .IsEqualTo(root.Usings[0].GetTrailingTrivia().ToFullString());
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Entry = typeof(EmptyStatementSyntax),
        Items = ItemCount.Multiple,
        Boundaries = Boundary.FirstEntry | Boundary.BetweenEntries | Boundary.EndOfFile
    )]
    public async Task ReformatBoundaries_merges_leading_and_trailing_edits_to_the_same_token()
    {
        CompilationUnitSyntax root = CSharpSyntaxTree.ParseText("    ; ; ;\r\n  // EOF\r").GetCompilationUnitRoot();
        FormattingOptions options = new(120, IndentStyle.Space, 4, null);
        FormatterTestMetadata.ValidateCurrentCase(options, AssertionKind.DirectOperation);

        (CompilationUnitSyntax result, bool changed) =
            root.ReformatBoundaries(
                [default(SyntaxToken), root.Members[0], root.Members[1], root.Members[2]],
                BoundaryLayout.Grouped(0, true),
                options,
                SyntaxFactory.LineFeed,
                CancellationToken.None
            );

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo(";\n;\n;\r\n  // EOF\r");
        await Assert.That(result.Members[1].GetFirstToken().LeadingTrivia.ToFullString()).IsEqualTo(string.Empty);
        await Assert.That(result.Members[1].GetLastToken().TrailingTrivia.ToFullString()).IsEqualTo("\n");
        await Assert.That(result.EndOfFileToken.ToFullString()).IsEqualTo(root.EndOfFileToken.ToFullString());

        (CompilationUnitSyntax second, bool secondChanged) =
            result.ReformatBoundaries(
                [default(SyntaxToken), result.Members[0], result.Members[1], result.Members[2]],
                BoundaryLayout.Grouped(0, true),
                options,
                SyntaxFactory.LineFeed,
                CancellationToken.None
            );

        await Assert.That(secondChanged).IsFalse();
        await Assert.That(ReferenceEquals(second, result)).IsTrue();
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Entry = typeof(UsingDirectiveSyntax),
        Items = ItemCount.Multiple,
        Boundaries = Boundary.BetweenEntries,
        Trivia = TriviaKind.MultilineComment,
        Gaps = Gap.MultipleBlankLines
    )]
    public async Task ReformatBoundaries_changes_only_selected_pairs_and_preserves_comment_grouping()
    {
        CompilationUnitSyntax root =
            CSharpSyntaxTree.ParseText(
                """
                    using System; /* trailing
                  exact */


                    /* next
                      detail */ using System.Collections.Generic; class C { }
                """
            ).GetCompilationUnitRoot();

        FormattingOptions options = new(120, IndentStyle.Space, 4, null);
        FormatterTestMetadata.ValidateCurrentCase(options, AssertionKind.DirectOperation);

        (CompilationUnitSyntax result, bool changed) =
            root.ReformatBoundaries(
                [root.Usings[0], root.Usings[1]],
                BoundaryLayout.Grouped(0, true),
                options,
                SyntaxFactory.LineFeed,
                CancellationToken.None
            );

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo(
            """
                using System; /* trailing
              exact */


            /* next
              detail */
            using System.Collections.Generic; class C { }
            """
        );

        await Assert.That(result.Usings[0].GetLeadingTrivia().ToFullString())
            .IsEqualTo(root.Usings[0].GetLeadingTrivia().ToFullString());
        await Assert.That(result.Members[0].ToFullString()).IsEqualTo(root.Members[0].ToFullString());
    }
}

using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public sealed class SyntaxTriviaExtensionsTests
{
    [Test]
    public async Task Normalize_line_endings_rewrites_end_of_line_trivia()
    {
        SyntaxTriviaList trivia =
            SyntaxFactory.TriviaList(
                SyntaxFactory.Whitespace("  "),
                SyntaxFactory.EndOfLine("\r\n"),
                SyntaxFactory.Comment("// comment"),
                SyntaxFactory.EndOfLine("\r\n")
            );

        SyntaxTriviaList result = trivia.NormalizeLineEndings(SyntaxFactory.EndOfLine("\n"));

        await Assert.That(result.ToFullString()).IsEqualTo("  \n// comment\n");
    }

    [Test]
    public async Task Normalize_same_line_value_leading_trivia_keeps_matching_single_whitespace()
    {
        SyntaxTriviaList trivia = SyntaxFactory.TriviaList(SyntaxFactory.Whitespace("    "));

        SyntaxTriviaList result = trivia.NormalizeSameLineValueLeadingTrivia("    ");

        await Assert.That(result.ToFullString()).IsEqualTo("    ");
    }

    [Test]
    public async Task Normalize_same_line_value_leading_trivia_replaces_non_matching_trivia()
    {
        SyntaxTriviaList trivia =
            SyntaxFactory.TriviaList(
                SyntaxFactory.Comment("/*note*/"),
                SyntaxFactory.Whitespace(" ")
            );

        SyntaxTriviaList result = trivia.NormalizeSameLineValueLeadingTrivia("  ");

        await Assert.That(result.ToFullString()).IsEqualTo("  ");
    }

    [Test]
    public async Task Contains_directive_trivia_detects_directives()
    {
        SyntaxTriviaList trivia = ParseClassKeyword("#nullable enable\nclass C { }").LeadingTrivia;

        await Assert.That(trivia.ContainsDirectiveTrivia()).IsTrue();
    }

    [Test]
    public async Task Contains_only_whitespace_returns_expected_value()
    {
        SyntaxTriviaList whitespaceOnly =
            SyntaxFactory.TriviaList(
                SyntaxFactory.Whitespace("  "),
                SyntaxFactory.Whitespace("\t")
            );

        SyntaxTriviaList withComment =
            SyntaxFactory.TriviaList(
                SyntaxFactory.Whitespace("  "),
                SyntaxFactory.Comment("// comment")
            );

        await Assert.That(whitespaceOnly.ContainsOnlyWhitespace()).IsTrue();
        await Assert.That(withComment.ContainsOnlyWhitespace()).IsFalse();
    }

    [Test]
    public async Task Append_new_line_replaces_trailing_whitespace()
    {
        SyntaxTriviaList trivia = SyntaxFactory.TriviaList(SyntaxFactory.Whitespace("  "));

        SyntaxTriviaList result = trivia.AppendNewLine(SyntaxFactory.EndOfLine("\n"));

        await Assert.That(result.ToFullString()).IsEqualTo("\n");
    }

    [Test]
    public async Task Append_new_line_replaces_existing_end_of_line_shape()
    {
        SyntaxTriviaList trivia =
            SyntaxFactory.TriviaList(
                SyntaxFactory.Whitespace("  "),
                SyntaxFactory.EndOfLine("\r\n")
            );

        SyntaxTriviaList result = trivia.AppendNewLine(SyntaxFactory.EndOfLine("\n"));

        await Assert.That(result.ToFullString()).IsEqualTo("  \n");
    }

    [Test]
    public async Task Append_new_line_appends_when_last_trivia_is_not_whitespace_or_end_of_line()
    {
        SyntaxTriviaList trivia = SyntaxFactory.TriviaList(SyntaxFactory.Comment("// comment"));

        SyntaxTriviaList result = trivia.AppendNewLine(SyntaxFactory.EndOfLine("\n"));

        await Assert.That(result.ToFullString()).IsEqualTo("// comment\n");
    }

    [Test]
    public async Task Has_same_content_as_requires_same_kind_and_text()
    {
        SyntaxTrivia whitespace = SyntaxFactory.Whitespace("  ");
        SyntaxTrivia sameWhitespace = SyntaxFactory.Whitespace("  ");
        SyntaxTrivia differentWhitespace = SyntaxFactory.Whitespace(" ");
        SyntaxTrivia lineEnding = SyntaxFactory.EndOfLine("  ");

        await Assert.That(whitespace.HasSameContentAs(sameWhitespace)).IsTrue();
        await Assert.That(whitespace.HasSameContentAs(differentWhitespace)).IsFalse();
        await Assert.That(whitespace.HasSameContentAs(lineEnding)).IsFalse();
    }

    [Test]
    public async Task Reformat_leading_trivia_returns_null_when_node_has_no_leading_trivia_and_no_requested_indentation()
    {
        SyntaxNodeOrToken classKeyword = ParseClassKeyword("class C { }");

        SyntaxTriviaList? result =
            classKeyword.ReformatLeadingTrivia(string.Empty, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task Reformat_leading_trivia_returns_requested_whitespace_when_node_has_no_leading_trivia()
    {
        SyntaxNodeOrToken classKeyword = ParseClassKeyword("class C { }");

        SyntaxTriviaList? result =
            classKeyword.ReformatLeadingTrivia(string.Empty, "    ", SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(result?.ToFullString()).IsEqualTo("    ");
    }

    [Test]
    public async Task Reformat_leading_trivia_anchors_single_line_comments()
    {
        SyntaxNodeOrToken node =
            ParseFirstLocalDeclaration(
                """
                class C
                {
                    void M()
                    {
                // note
                var value = 1;
                    }
                }
                """
            );

        SyntaxTriviaList? result =
            node.ReformatLeadingTrivia("        ", SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(result?.ToFullString()).IsEqualTo("        // note\n        ");
    }

    [Test]
    public async Task Reformat_leading_trivia_reindents_multiline_comments()
    {
        SyntaxNodeOrToken node =
            ParseFirstLocalDeclaration(
                """
                class C
                {
                    void M()
                    {
                  /*first
                   second*/
                  var value = 1;
                    }
                }
                """
            );

        SyntaxTriviaList? result =
            node.ReformatLeadingTrivia("        ", SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(result?.ToFullString()).IsEqualTo("        /*first\n        second*/\n        ");
    }

    [Test]
    public async Task Reformat_leading_trivia_inserts_new_line_before_last_indentation_after_inline_comment()
    {
        SyntaxNodeOrToken node =
            ParseFirstLocalDeclaration(
                """
                class C
                {
                    void M()
                    {
                        /*note*/ var value = 1;
                    }
                }
                """
            );

        SyntaxTriviaList? result =
            node.ReformatLeadingTrivia("        ", "            ", SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(result?.ToFullString()).IsEqualTo("        /*note*/\n            ");
    }

    private static SyntaxToken ParseClassKeyword(string source)
        => CSharpSyntaxTree.ParseText(source)
            .GetRoot()
            .DescendantTokens()
            .First(static token => token.IsKind(SyntaxKind.ClassKeyword));

    private static LocalDeclarationStatementSyntax ParseFirstLocalDeclaration(string source)
        => CSharpSyntaxTree.ParseText(source)
            .GetRoot()
            .DescendantNodes()
            .OfType<LocalDeclarationStatementSyntax>()
            .Single();
}

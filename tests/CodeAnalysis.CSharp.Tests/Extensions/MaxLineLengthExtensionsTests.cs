using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public class MaxLineLengthExtensionsTests
{
    [Test]
    public async Task Full_line_width_counts_a_non_bmp_character_as_two_utf16_units()
    {
        IdentifierNameSyntax node =
            SyntaxFactory.IdentifierName(
                SyntaxFactory.Identifier("value")
                    .WithTrailingTrivia(SyntaxFactory.Space, SyntaxFactory.Comment("/* 😀 */"))
            );

        // The emoji is one Unicode code point but two UTF-16 chars; the existing width rule counts chars.
        FormattingOptions atLimit = new(14, IndentStyle.Space, 4, EndOfLine.Infer);
        FormattingOptions aboveLimit = new(13, IndentStyle.Space, 4, EndOfLine.Infer);

        await Assert.That(node.Identifier.IsMaxLineLengthExceeded(atLimit, CancellationToken.None)).IsFalse();
        await Assert.That(node.Identifier.IsMaxLineLengthExceeded(aboveLimit, CancellationToken.None)).IsTrue();
        await Assert.That(node.IsMaxLineLengthExceeded(atLimit, node.Identifier, CancellationToken.None)).IsFalse();
        await Assert.That(node.IsMaxLineLengthExceeded(aboveLimit, node.Identifier, CancellationToken.None)).IsTrue();
    }

    [Test]
    [Arguments(2u, 11u)]
    [Arguments(3u, 13u)]
    [Arguments(4u, 15u)]
    [Arguments(8u, 23u)]
    public async Task Line_width_counts_each_tab_as_configured_size(uint indentSize, uint expectedWidth)
    {
        IdentifierNameSyntax node =
            SyntaxFactory.IdentifierName(
                SyntaxFactory.Identifier("value")
                    .WithLeadingTrivia(SyntaxFactory.Whitespace(" \t"))
                    .WithTrailingTrivia(SyntaxFactory.Whitespace("\t "))
            );

        FormattingOptions atLimit = new(expectedWidth, IndentStyle.Space, indentSize, EndOfLine.Infer);
        FormattingOptions aboveLimit = new(expectedWidth - 1, IndentStyle.Space, indentSize, EndOfLine.Infer);

        // Five identifier characters, two spaces, and a tab on each side of the token.
        // Both measurement entrypoints must count fixed tab widths, not tab stops.
        await Assert.That(node.Identifier.IsMaxLineLengthExceeded(atLimit, CancellationToken.None)).IsFalse();
        await Assert.That(node.Identifier.IsMaxLineLengthExceeded(aboveLimit, CancellationToken.None)).IsTrue();
        await Assert.That(node.IsMaxLineLengthExceeded(atLimit, node.Identifier, CancellationToken.None)).IsFalse();
        await Assert.That(node.IsMaxLineLengthExceeded(aboveLimit, node.Identifier, CancellationToken.None)).IsTrue();
    }

    [Test]
    [Arguments(2u, 15u)]
    [Arguments(4u, 17u)]
    public async Task Syntax_width_counts_an_inner_tab_as_configured_size_and_excludes_boundary_trivia(
        uint indentSize,
        uint expectedWidth
    )
    {
        BinaryExpressionSyntax binary =
            (BinaryExpressionSyntax)SyntaxFactory.ParseExpression("\t a\t/* c */ && b \t// outside");

        SyntaxToken first = binary.GetFirstToken();
        SyntaxToken last = binary.GetLastToken();

        // "a", a tab, "/* c */ && b": the comment keeps the gap as written, so its tab counts; the leading and
        // trailing trivia do not.
        await Assert.That(first.IsSyntaxWidthExceeded(last, expectedWidth, indentSize, CancellationToken.None)).IsFalse();
        await Assert.That(first.IsSyntaxWidthExceeded(last, expectedWidth - 1, indentSize, CancellationToken.None)).IsTrue();
    }

    [Test]
    public async Task Joined_syntax_width_counts_a_tab_inside_a_comment_as_configured_size()
    {
        CollectionExpressionSyntax collection =
            (CollectionExpressionSyntax)SyntaxFactory.ParseExpression("[12345, /*\t*/1, -\n    2]");

        SyntaxToken first = collection.GetFirstToken();
        SyntaxToken last = collection.GetLastToken();

        // Joined: "[12345, /*", the tab at the configured size 4, "*/1, -2]". A tab inside a comment counts as it
        // does on one line.
        await Assert.That(first.IsJoinedSyntaxWidthExceeded(last, 22, 4, CancellationToken.None)).IsFalse();
        await Assert.That(first.IsJoinedSyntaxWidthExceeded(last, 21, 4, CancellationToken.None)).IsTrue();
    }

    [Test]
    public async Task Syntax_width_counts_whitespace_only_gaps_at_their_inline_spacing_width()
    {
        BinaryExpressionSyntax binary = (BinaryExpressionSyntax)SyntaxFactory.ParseExpression("a\t&&   b");

        SyntaxToken first = binary.GetFirstToken();
        SyntaxToken last = binary.GetLastToken();

        // Measured as "a && b": each operator gap counts as the one space inline spacing will set.
        await Assert.That(first.IsSyntaxWidthExceeded(last, 6, 4, CancellationToken.None)).IsFalse();
        await Assert.That(first.IsSyntaxWidthExceeded(last, 5, 4, CancellationToken.None)).IsTrue();
    }

    [Test]
    public async Task Scoped_line_width_uses_corrected_indentation()
    {
        MethodDeclarationSyntax original =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    int M() => 0;
                }
                """
            );

        MethodDeclarationSyntax corrected = original.WithLeadingTrivia(SyntaxFactory.Whitespace("        "));
        SyntaxToken expressionStart = corrected.ExpressionBody!.Expression.GetFirstToken();

        await Assert.That(corrected.IsMaxLineLengthExceeded(new FormattingOptions(20, IndentStyle.Space, 4, EndOfLine.Infer), expressionStart, CancellationToken.None)).IsTrue();
        await Assert.That(corrected.IsMaxLineLengthExceeded(new FormattingOptions(21, IndentStyle.Space, 4, EndOfLine.Infer), expressionStart, CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task Scoped_line_width_uses_introduced_break()
    {
        MethodDeclarationSyntax original =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    int M() => 0;
                }
                """
            );

        MethodDeclarationSyntax corrected =
            original.WithParameterList(original.ParameterList.WithTrailingTrivia(SyntaxFactory.EndOfLine("\n")));

        SyntaxToken expressionStart = corrected.ExpressionBody!.Expression.GetFirstToken();

        await Assert.That(corrected.IsMaxLineLengthExceeded(new FormattingOptions(4, IndentStyle.Space, 4, EndOfLine.Infer), expressionStart, CancellationToken.None)).IsTrue();
        await Assert.That(corrected.IsMaxLineLengthExceeded(new FormattingOptions(5, IndentStyle.Space, 4, EndOfLine.Infer), expressionStart, CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task Scoped_line_width_ignores_rewritten_surroundings_of_attached_method()
    {
        ClassDeclarationSyntax original =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>("class C { int M() => 0; int field; }");

        SyntaxToken fieldName = ((FieldDeclarationSyntax)original.Members[1]).Declaration.Variables[0].Identifier;
        ClassDeclarationSyntax corrected =
            original.ReplaceToken(fieldName, SyntaxFactory.Identifier("longField").WithTriviaFrom(fieldName))
                .WithIdentifier(SyntaxFactory.Identifier("LongClass").WithTriviaFrom(original.Identifier));

        MethodDeclarationSyntax method = (MethodDeclarationSyntax)corrected.Members[0];
        SyntaxToken expressionStart = method.ExpressionBody!.Expression.GetFirstToken();

        // Only "int M() => 0; " contributes, including the method's trailing space.
        await Assert.That(
            method.IsMaxLineLengthExceeded(new FormattingOptions(13, IndentStyle.Space, 4, EndOfLine.Infer), expressionStart, CancellationToken.None)
        ).IsTrue();
        await Assert.That(
            method.IsMaxLineLengthExceeded(new FormattingOptions(14, IndentStyle.Space, 4, EndOfLine.Infer), expressionStart, CancellationToken.None)
        ).IsFalse();
    }

    [Test]
    [Arguments("\n")]
    [Arguments("\r\n")]
    [Arguments("\r")]
    [Arguments("\u0085")]
    [Arguments("\u2028")]
    [Arguments("\u2029")]
    public async Task Full_line_width_stops_at_embedded_comment_breaks_in_current_trivia(string lineEnding)
    {
        SyntaxToken token =
            SyntaxFactory.Identifier("value")
                .WithLeadingTrivia(SyntaxFactory.Comment("/* before" + lineEnding + "*/"), SyntaxFactory.Whitespace("\t"))
                .WithTrailingTrivia(SyntaxFactory.Space, SyntaxFactory.Comment("/* after" + lineEnding + "ignored */"));

        IdentifierNameSyntax node = SyntaxFactory.IdentifierName(token);

        await Assert.That(node.IsMaxLineLengthExceeded(new FormattingOptions(19, IndentStyle.Space, 4, EndOfLine.Infer), node.Identifier, CancellationToken.None)).IsTrue();
        await Assert.That(node.IsMaxLineLengthExceeded(new FormattingOptions(20, IndentStyle.Space, 4, EndOfLine.Infer), node.Identifier, CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task Full_line_width_stops_at_embedded_literal_break()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    string M() =>
                        @"first
                A much longer second line does not contribute to the first line";
                }
                """
            );

        SyntaxToken literal = node.ExpressionBody!.Expression.GetFirstToken();

        await Assert.That(node.IsMaxLineLengthExceeded(new FormattingOptions(14, IndentStyle.Space, 4, EndOfLine.Infer), literal, CancellationToken.None)).IsTrue();
        await Assert.That(node.IsMaxLineLengthExceeded(new FormattingOptions(15, IndentStyle.Space, 4, EndOfLine.Infer), literal, CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task Full_line_width_includes_end_of_file_trivia()
    {
        CompilationUnitSyntax root = SyntaxFactory.ParseCompilationUnit("class C { }");
        CompilationUnitSyntax corrected =
            root.WithEndOfFileToken(root.EndOfFileToken.WithLeadingTrivia(SyntaxFactory.Comment("/* end */")));

        SyntaxToken closingBrace = ((ClassDeclarationSyntax)corrected.Members[0]).CloseBraceToken;

        await Assert.That(corrected.IsMaxLineLengthExceeded(new FormattingOptions(19, IndentStyle.Space, 4, EndOfLine.Infer), closingBrace, CancellationToken.None)).IsTrue();
        await Assert.That(corrected.IsMaxLineLengthExceeded(new FormattingOptions(20, IndentStyle.Space, 4, EndOfLine.Infer), closingBrace, CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task Scoped_line_width_does_not_borrow_exterior_text_after_detaching_method()
    {
        MethodDeclarationSyntax original =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>("class C { int M() => 0; int field; }");

        MethodDeclarationSyntax replacement = original.WithLeadingTrivia(SyntaxFactory.Space);
        SyntaxToken expressionStart = replacement.ExpressionBody!.Expression.GetFirstToken();

        // The replacement contains " int M() => 0; "; exterior class/member tokens are not borrowed.
        await Assert.That(
            replacement.IsMaxLineLengthExceeded(new FormattingOptions(14, IndentStyle.Space, 4, EndOfLine.Infer), expressionStart, CancellationToken.None)
        ).IsTrue();
        await Assert.That(
            replacement.IsMaxLineLengthExceeded(new FormattingOptions(15, IndentStyle.Space, 4, EndOfLine.Infer), expressionStart, CancellationToken.None)
        ).IsFalse();
    }

    [Test]
    public async Task Full_line_width_does_not_carry_exterior_prefix_onto_continuation()
    {
        MethodDeclarationSyntax original =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C { int M() =>
                    0;
                }
                """
            );

        MethodDeclarationSyntax replacement = original.WithLeadingTrivia(SyntaxFactory.Space);
        SyntaxToken expressionStart = replacement.ExpressionBody!.Expression.GetFirstToken();

        await Assert.That(
            replacement.IsMaxLineLengthExceeded(new FormattingOptions(6, IndentStyle.Space, 4, EndOfLine.Infer), expressionStart, CancellationToken.None)
        ).IsFalse();
    }

    [Test]
    public async Task IsMaxLineLengthExceeded_returns_false_when_max_line_length_not_exceeded()
    {
        // LocalDeclarationStatementSyntax includes `;`
        LocalDeclarationStatementSyntax node =
            CSharpSyntaxTree.ParseFirst<LocalDeclarationStatementSyntax>(
                """
                class C
                {
                    void M()
                    {
                        var value = 1;
                    }
                }
                """
            );

        await Assert.That(node.IsMaxLineLengthExceeded(new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Infer), node.GetLastToken(), CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task IsMaxLineLengthExceeded_returns_false_when_max_line_length_is_on_edge()
    {
        // LocalDeclarationStatementSyntax includes `;`
        LocalDeclarationStatementSyntax node =
            CSharpSyntaxTree.ParseFirst<LocalDeclarationStatementSyntax>(
                """
                class C
                {
                    void M()
                    {
                        var value = 1;
                    }
                }
                """
            );

        await Assert.That(node.IsMaxLineLengthExceeded(new FormattingOptions(22, IndentStyle.Space, 4, EndOfLine.Infer), node.GetLastToken(), CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task IsMaxLineLengthExceeded_returns_true_when_max_line_length_exceeded()
    {
        // LocalDeclarationStatementSyntax includes `;`
        LocalDeclarationStatementSyntax node =
            CSharpSyntaxTree.ParseFirst<LocalDeclarationStatementSyntax>(
                """
                class C
                {
                    void M()
                    {
                        var value = 1;
                    }
                }
                """
            );

        await Assert.That(node.IsMaxLineLengthExceeded(new FormattingOptions(21, IndentStyle.Space, 4, EndOfLine.Infer), node.GetLastToken(), CancellationToken.None)).IsTrue();
    }
}

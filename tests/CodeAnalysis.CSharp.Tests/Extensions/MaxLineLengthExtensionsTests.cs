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
    public async Task Contextual_line_width_uses_current_edge_trivia_once_and_retains_exterior_tokens()
    {
        LocalFunctionStatementSyntax original =
            CSharpSyntaxTree.ParseFirst<LocalFunctionStatementSyntax>("int a; void L() { } int b;");

        LocalFunctionStatementSyntax current =
            original.WithLeadingTrivia(SyntaxFactory.Whitespace("  "))
                .WithTrailingTrivia(SyntaxFactory.Whitespace("   "));

        // Actual line: "int a;   void L() { }   int b;" (30 characters).
        await Assert.That(
            current.IsMaxLineLengthExceeded(
                new FormattingOptions(29, IndentStyle.Space, 4, null), current.Identifier, original, CancellationToken.None
            )
        ).IsTrue();
        await Assert.That(
            current.IsMaxLineLengthExceeded(
                new FormattingOptions(30, IndentStyle.Space, 4, null), current.Identifier, original, CancellationToken.None
            )
        ).IsFalse();
    }

    [Test]
    public async Task Contextual_line_width_stops_at_new_breaks_before_reaching_original_exterior()
    {
        LocalFunctionStatementSyntax original =
            CSharpSyntaxTree.ParseFirst<LocalFunctionStatementSyntax>("int a; void L() { } int b;");

        LocalFunctionStatementSyntax current =
            original.WithLeadingTrivia(SyntaxFactory.LineFeed, SyntaxFactory.Whitespace("    "))
                .WithTrailingTrivia(SyntaxFactory.LineFeed);

        // Only "    void L() { }" (16 characters) remains on the measured line.
        await Assert.That(
            current.IsMaxLineLengthExceeded(
                new FormattingOptions(15, IndentStyle.Space, 4, null), current.Identifier, original, CancellationToken.None
            )
        ).IsTrue();
        await Assert.That(
            current.IsMaxLineLengthExceeded(
                new FormattingOptions(16, IndentStyle.Space, 4, null), current.Identifier, original, CancellationToken.None
            )
        ).IsFalse();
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

        await Assert.That(corrected.IsMaxLineLengthExceeded(new FormattingOptions(20, IndentStyle.Space, 4, null), expressionStart, CancellationToken.None)).IsTrue();
        await Assert.That(corrected.IsMaxLineLengthExceeded(new FormattingOptions(21, IndentStyle.Space, 4, null), expressionStart, CancellationToken.None)).IsFalse();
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

        await Assert.That(corrected.IsMaxLineLengthExceeded(new FormattingOptions(4, IndentStyle.Space, 4, null), expressionStart, CancellationToken.None)).IsTrue();
        await Assert.That(corrected.IsMaxLineLengthExceeded(new FormattingOptions(5, IndentStyle.Space, 4, null), expressionStart, CancellationToken.None)).IsFalse();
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
            method.IsMaxLineLengthExceeded(new FormattingOptions(13, IndentStyle.Space, 4, null), expressionStart, CancellationToken.None)
        ).IsTrue();
        await Assert.That(
            method.IsMaxLineLengthExceeded(new FormattingOptions(14, IndentStyle.Space, 4, null), expressionStart, CancellationToken.None)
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

        await Assert.That(node.IsMaxLineLengthExceeded(new FormattingOptions(19, IndentStyle.Space, 4, null), node.Identifier, CancellationToken.None)).IsTrue();
        await Assert.That(node.IsMaxLineLengthExceeded(new FormattingOptions(20, IndentStyle.Space, 4, null), node.Identifier, CancellationToken.None)).IsFalse();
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

        await Assert.That(node.IsMaxLineLengthExceeded(new FormattingOptions(14, IndentStyle.Space, 4, null), literal, CancellationToken.None)).IsTrue();
        await Assert.That(node.IsMaxLineLengthExceeded(new FormattingOptions(15, IndentStyle.Space, 4, null), literal, CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task Full_line_width_includes_end_of_file_trivia()
    {
        CompilationUnitSyntax root = SyntaxFactory.ParseCompilationUnit("class C { }");
        CompilationUnitSyntax corrected =
            root.WithEndOfFileToken(root.EndOfFileToken.WithLeadingTrivia(SyntaxFactory.Comment("/* end */")));

        SyntaxToken closingBrace = ((ClassDeclarationSyntax)corrected.Members[0]).CloseBraceToken;

        await Assert.That(corrected.IsMaxLineLengthExceeded(new FormattingOptions(19, IndentStyle.Space, 4, null), closingBrace, CancellationToken.None)).IsTrue();
        await Assert.That(corrected.IsMaxLineLengthExceeded(new FormattingOptions(20, IndentStyle.Space, 4, null), closingBrace, CancellationToken.None)).IsFalse();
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
            replacement.IsMaxLineLengthExceeded(new FormattingOptions(14, IndentStyle.Space, 4, null), expressionStart, CancellationToken.None)
        ).IsTrue();
        await Assert.That(
            replacement.IsMaxLineLengthExceeded(new FormattingOptions(15, IndentStyle.Space, 4, null), expressionStart, CancellationToken.None)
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
            replacement.IsMaxLineLengthExceeded(new FormattingOptions(6, IndentStyle.Space, 4, null), expressionStart, CancellationToken.None)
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

        await Assert.That(node.IsMaxLineLengthExceeded(new FormattingOptions(120, IndentStyle.Space, 4, null), node.GetLastToken(), CancellationToken.None)).IsFalse();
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

        await Assert.That(node.IsMaxLineLengthExceeded(new FormattingOptions(22, IndentStyle.Space, 4, null), node.GetLastToken(), CancellationToken.None)).IsFalse();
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

        await Assert.That(node.IsMaxLineLengthExceeded(new FormattingOptions(21, IndentStyle.Space, 4, null), node.GetLastToken(), CancellationToken.None)).IsTrue();
    }
}

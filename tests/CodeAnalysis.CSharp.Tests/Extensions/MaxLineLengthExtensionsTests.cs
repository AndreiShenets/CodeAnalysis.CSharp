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
    public async Task Full_line_width_uses_corrected_ancestor_indentation_for_descendant()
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

        await Assert.That(expressionStart.IsMaxLineLengthExceeded(new FormattingOptions(20, IndentStyle.Space, 4, null), CancellationToken.None)).IsTrue();
        await Assert.That(expressionStart.IsMaxLineLengthExceeded(new FormattingOptions(21, IndentStyle.Space, 4, null), CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task Full_line_width_uses_ancestor_introduced_break_for_descendant()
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

        await Assert.That(expressionStart.IsMaxLineLengthExceeded(new FormattingOptions(4, IndentStyle.Space, 4, null), CancellationToken.None)).IsTrue();
        await Assert.That(expressionStart.IsMaxLineLengthExceeded(new FormattingOptions(5, IndentStyle.Space, 4, null), CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task Full_line_width_uses_rewritten_surroundings_when_descendant_is_detached()
    {
        ClassDeclarationSyntax original =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>("class C { int M() => 0; int field; }");

        SyntaxToken fieldName = ((FieldDeclarationSyntax)original.Members[1]).Declaration.Variables[0].Identifier;
        ClassDeclarationSyntax corrected =
            original.ReplaceToken(fieldName, SyntaxFactory.Identifier("longField").WithTriviaFrom(fieldName))
                .WithIdentifier(SyntaxFactory.Identifier("LongClass").WithTriviaFrom(original.Identifier));

        MethodDeclarationSyntax context = (MethodDeclarationSyntax)corrected.Members[0];
        MethodDeclarationSyntax replacement = context.WithLeadingTrivia(SyntaxFactory.Space);
        SyntaxToken expressionStart = replacement.ExpressionBody!.Expression.GetFirstToken();

        // Both surrounding replacements and the detached method's new whitespace contribute.
        await Assert.That(
            replacement.IsMaxLineLengthExceeded(new FormattingOptions(48, IndentStyle.Space, 4, null), context, expressionStart, CancellationToken.None)
        ).IsTrue();
        await Assert.That(
            replacement.IsMaxLineLengthExceeded(new FormattingOptions(49, IndentStyle.Space, 4, null), context, expressionStart, CancellationToken.None)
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

        await Assert.That(token.IsMaxLineLengthExceeded(new FormattingOptions(19, IndentStyle.Space, 4, null), CancellationToken.None)).IsTrue();
        await Assert.That(token.IsMaxLineLengthExceeded(new FormattingOptions(20, IndentStyle.Space, 4, null), CancellationToken.None)).IsFalse();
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

        await Assert.That(literal.IsMaxLineLengthExceeded(new FormattingOptions(14, IndentStyle.Space, 4, null), CancellationToken.None)).IsTrue();
        await Assert.That(literal.IsMaxLineLengthExceeded(new FormattingOptions(15, IndentStyle.Space, 4, null), CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task Full_line_width_includes_end_of_file_trivia()
    {
        CompilationUnitSyntax root = SyntaxFactory.ParseCompilationUnit("class C { }");
        CompilationUnitSyntax corrected =
            root.WithEndOfFileToken(root.EndOfFileToken.WithLeadingTrivia(SyntaxFactory.Comment("/* end */")));

        SyntaxToken closingBrace = ((ClassDeclarationSyntax)corrected.Members[0]).CloseBraceToken;

        await Assert.That(closingBrace.IsMaxLineLengthExceeded(new FormattingOptions(19, IndentStyle.Space, 4, null), CancellationToken.None)).IsTrue();
        await Assert.That(closingBrace.IsMaxLineLengthExceeded(new FormattingOptions(20, IndentStyle.Space, 4, null), CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task Full_line_width_retains_exterior_text_after_detaching_host()
    {
        MethodDeclarationSyntax original =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>("class C { int M() => 0; int field; }");

        MethodDeclarationSyntax replacement = original.WithLeadingTrivia(SyntaxFactory.Space);
        SyntaxToken expressionStart = replacement.ExpressionBody!.Expression.GetFirstToken();

        // The original line is 36 characters; the replacement adds one leading space.
        await Assert.That(
            replacement.IsMaxLineLengthExceeded(new FormattingOptions(36, IndentStyle.Space, 4, null), original, expressionStart, CancellationToken.None)
        ).IsTrue();
        await Assert.That(
            replacement.IsMaxLineLengthExceeded(new FormattingOptions(37, IndentStyle.Space, 4, null), original, expressionStart, CancellationToken.None)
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
            replacement.IsMaxLineLengthExceeded(new FormattingOptions(6, IndentStyle.Space, 4, null), original, expressionStart, CancellationToken.None)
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

        await Assert.That(node.GetLastToken().IsMaxLineLengthExceeded(new FormattingOptions(120, IndentStyle.Space, 4, null), CancellationToken.None)).IsFalse();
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

        await Assert.That(node.GetLastToken().IsMaxLineLengthExceeded(new FormattingOptions(22, IndentStyle.Space, 4, null), CancellationToken.None)).IsFalse();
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

        await Assert.That(node.GetLastToken().IsMaxLineLengthExceeded(new FormattingOptions(21, IndentStyle.Space, 4, null), CancellationToken.None)).IsTrue();
    }
}

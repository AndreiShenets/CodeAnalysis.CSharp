using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public sealed class SyntaxTriviaExtensionsTests
{
    [Test]
    public async Task ReformatLeadingTrivia_returns_not_changed_when_no_leading_trivia()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                "class C { }"
            );

        (_, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: string.Empty,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        await Assert.That(changed).IsFalse();
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_simple_indent_leading_trivia()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                "class C { }"
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "    ",
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo("    ");
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_simple_deindent_leading_trivia()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                "      class C { }"
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: string.Empty,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_simple_comment()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                
                // Comment
                class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "    ",
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            """

                // Comment
                
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_simple_comment_and_deindent()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                
                    // Comment
                    class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: string.Empty,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            """

            // Comment
            
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_simple_multiline_comment()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                
                /* multi
                line */
                class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "    ",
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            """

                /* multi
                line */
                
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_simple_multiline_comment_and_deindent()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                
                    /* multi
                    line */
                    class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "    ",
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            """

            /* multi
            line */
            
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_wrapping_multiline_comment_without_whitespaces()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """

                /* multi
                line */class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "    ",
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            """

                /* multi
                line */
                
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_wrapping_multiline_comment_with_whitespaces()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """

                /* multi
                line */  class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "    ",
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            """

                /* multi
                line */
                
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_wrapping_multiline_comment_with_new_line_and_incorrect_whitespaces()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """

                /* multi
                line */
                  class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "    ",
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            """

                /* multi
                line */
                
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_complex_multiline_comment()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """

                /* multi
                    line1
                        line2
                    line3
                line */
                class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "    ",
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            """

                /* multi
                    line1
                        line2
                    line3
                line */
                
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_complex_multiline_comment_and_deindent()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """

                /* multi
                    line1
                        line2
                    line3
                line */
                class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "    ",
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            """

                /* multi
                    line1
                        line2
                    line3
                line */
                
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_complex_multiline_comment_with_deindented_part()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """

                    /* multi
                        line1
                            line2
                        line3
                deindented
                    line */
                    class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "        ",
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            """

                    /* multi
                        line1
                            line2
                        line3
                deindented
                    line */
                    
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_complex_multiline_comment_with_deindented_part_and_deindent()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """

                    /* multi
                        line1
                            line2
                        line3
                deindented
                    line */
                    class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: string.Empty,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            """

            /* multi
                line1
                    line2
                line3
            deindented
            line */
            
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_chaining_multiline_comments()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """

                /* multi
                    line1 */ /* line2
                    line3
                line */
                class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "    ",
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            """

                /* multi
                    line1 */ /* line2
                    line3
                line */
                
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_chaining_multiline_and_simple_comments()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """

                /* multi
                    line1 */ // Comment
                class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "    ",
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            """

                /* multi
                line1 */ // Comment
                
            """
        );
    }


    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_complex_comments_and_different_ident_for_last()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """

                // Comment1
                /* Comment2
                        Comment3 */ // Comment4 
                        /* Comment5
                    Comment6 */
                // Comment
                class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "        ",
                    expectedLastIndentation: "    ",
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            """

                    // Comment1
                    /* Comment2
                            Comment3 */ // Comment4 
                    /* Comment5
                        Comment6 */
                    // Comment
                
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_deindent_complex_comments_and_different_ident_for_last()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """

                                // Comment1
                                /* Comment2
                                        Comment3 */ // Comment4 
                                        /* Comment5
                                    Comment6 */
                                // Comment
                                class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "        ",
                    expectedLastIndentation: "    ",
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            """

                    // Comment1
                    /* Comment2
                            Comment3 */ // Comment4 
                    /* Comment5
                        Comment6 */
                    // Comment
                
            """
        );
    }
}

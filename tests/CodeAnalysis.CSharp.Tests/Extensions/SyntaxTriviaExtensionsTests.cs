using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public sealed class SyntaxTriviaExtensionsTests
{
    [Test]
    [Arguments("")]
    [Arguments("   ")]
    [Arguments("\t  ")]
    [Arguments("/* first */\t/* second */")]
    [Arguments("   /* first */  /* second */\t ")]
    public async Task ReformatBoundaryTrivia_preserves_inline_whitespace_and_ownership(string boundary)
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                $$"""
                class C
                {
                    void M(){{boundary}}{ }
                }
                """
            );

        SyntaxToken previous = node.ParameterList.GetLastToken();
        BlockSyntax following = node.Body!;
        FormattingOptions options = new(120, IndentStyle.Tab, 4, "\r\n");

        (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
            previous.ReformatBoundaryTrivia(following, options, 1, false, SyntaxFactory.EndOfLine("\r\n"), CancellationToken.None);

        await Assert.That(trailingChanged).IsFalse();
        await Assert.That(leadingChanged).IsFalse();
        await Assert.That(trailing.ToFullString()).IsEqualTo(previous.TrailingTrivia.ToFullString());
        await Assert.That(leading.ToFullString()).IsEqualTo(following.GetLeadingTrivia().ToFullString());
    }

    [Test]
    [Arguments("\n", false)]
    [Arguments("\r\n", false)]
    [Arguments("\r", false)]
    [Arguments("\n", true)]
    [Arguments("\r\n", true)]
    [Arguments("\r", true)]
    public async Task ReformatBoundaryTrivia_removes_gaps_without_joining_code(string lineEnding, bool useTabs)
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M()

                	
                { }
                }
                """.ReplaceLineEndings(lineEnding)
            );

        FormattingOptions options = new(120, useTabs ? IndentStyle.Tab : IndentStyle.Space, 2, null);

        (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
            node.ParameterList.GetLastToken()
                .ReformatBoundaryTrivia(node.Body, options, 1, false, SyntaxFactory.EndOfLine(lineEnding), CancellationToken.None);

        await Assert.That(trailingChanged || leadingChanged).IsTrue();
        await Assert.That(trailing.ToFullString() + leading.ToFullString()).IsEqualTo(lineEnding + (useTabs ? "\t" : "  "));
    }

    [Test]
    public async Task ReformatBoundaryTrivia_breaks_code_without_changing_inline_comment_spacing()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    public  /* first */	 static void M() { }
                }
                """
            );

        FormattingOptions options = new(120, IndentStyle.Space, 4, null);

        (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
            node.Modifiers[0].ReformatBoundaryTrivia(
                node.Modifiers[1], options, 2, true, SyntaxFactory.EndOfLine("\n"), CancellationToken.None
            );

        await Assert.That(trailingChanged || leadingChanged).IsTrue();
        await Assert.That(trailing.ToFullString() + leading.ToFullString()).IsEqualTo("  /* first */\n        ");
    }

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
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo("    ");
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_simple_indent_leading_trivia_with_mixed_content()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                "\t  class C { }"
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "        ",
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo("        ");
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
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_simple_deindent_leading_trivia_with_mixed_content()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                "\t  class C { }"
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: string.Empty,
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
    public async Task ReformatLeadingTrivia_return_not_changed_when_multiline_comment_properly_formatted()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                    /* multi
                    line */
                    class C { }
                """
            );

        (_, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "    ",
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        await Assert.That(changed).IsFalse();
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
                    expectedIndentation: string.Empty,
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
    public async Task ReformatLeadingTrivia_reformats_when_wrapping_multiline_comment_without_whitespaces_and_deindent()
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
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
    public async Task ReformatLeadingTrivia_reformats_when_wrapping_multiline_comment_with_whitespaces_and_deindent()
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
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
    public async Task ReformatLeadingTrivia_reformats_when_different_indentation_for_last_expected_with_no_leading_trivia()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                class C 
                { 
                }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.CloseBraceToken.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "        ",
                    expectedLastIndentation: "    ",
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            """
                
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_method_body_when_different_indentation_for_last_expected_already_canonical()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static void M<T>(T param1, T param2)
                    {
                    }
                }
                """
            );

        (_, bool changed) =
            node.Body!.CloseBraceToken.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "        ",
                    expectedLastIndentation: "    ",
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );
        await Assert.That(changed).IsFalse();
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_different_indentation_for_last_expected_with_leading_complex_trivia()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                class C 
                { 
                
                // Comment
                /* multiline
                comment*/}
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.CloseBraceToken.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "        ",
                    expectedLastIndentation: "    ",
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            """
            
                    // Comment
                    /* multiline
                    comment*/
                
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
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
    public async Task ReformatLeadingTrivia_reformats_when_simple_indent_leading_trivia_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                "class C { }"
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "\t",
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo("\t");
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_simple_indent_leading_trivia_with_mixed_content_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                "\t  class C { }"
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "\t\t",
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo("\t\t");
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_simple_deindent_leading_trivia_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                "\tclass C { }"
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: string.Empty,
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_simple_deindent_leading_trivia_with_mixed_content_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                "\t  class C { }"
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: string.Empty,
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_simple_comment_for_tab_style()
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
                    expectedIndentation: "\t",
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            $"""

            {"\t"}// Comment
            {"\t"}
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_simple_comment_and_deindent_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                $$"""
                
                {{"\t"}}// Comment
                {{"\t"}}class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: string.Empty,
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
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
    public async Task ReformatLeadingTrivia_reformats_when_simple_multiline_comment_for_tab_style()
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
                    expectedIndentation: "\t",
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            $"""

            {"\t"}/* multi
            {"\t"}line */
            {"\t"}
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_return_not_changed_when_multiline_comment_properly_formatted_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                $$"""
                {{"\t"}}/* multi
                {{"\t"}}line */
                {{"\t"}}class C { }
                """
            );

        (_, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "\t",
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        await Assert.That(changed).IsFalse();
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_simple_multiline_comment_and_deindent_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                $$"""
                
                {{"\t"}}/* multi
                {{"\t"}}line */
                {{"\t"}}class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: string.Empty,
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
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
    public async Task ReformatLeadingTrivia_reformats_when_wrapping_multiline_comment_without_whitespaces_for_tab_style()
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
                    expectedIndentation: "\t",
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            $"""

            {"\t"}/* multi
            {"\t"}line */
            {"\t"}
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_wrapping_multiline_comment_with_whitespaces_for_tab_style()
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
                    expectedIndentation: "\t",
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            $"""

            {"\t"}/* multi
            {"\t"}line */
            {"\t"}
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_wrapping_multiline_comment_without_whitespaces_and_deindnet_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                $$"""

                {{"\t"}}{{"\t"}}/* multi
                {{"\t"}}{{"\t"}}line */class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "\t",
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            $"""

            {"\t"}/* multi
            {"\t"}line */
            {"\t"}
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_wrapping_multiline_comment_with_whitespaces_and_deindent_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                $$"""

                {{"\t"}}{{"\t"}}/* multi
                {{"\t"}}{{"\t"}}line */  class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "\t",
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            $"""

            {"\t"}/* multi
            {"\t"}line */
            {"\t"}
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_wrapping_multiline_comment_with_new_line_and_incorrect_indent_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                $$"""

                /* multi
                line */
                {{"\t"}}{{"\t"}}class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "\t",
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            $"""

            {"\t"}/* multi
            {"\t"}line */
            {"\t"}
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_complex_multiline_comment_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                $$"""

                /* multi
                {{"\t"}}line1
                {{"\t"}}{{"\t"}}line2
                {{"\t"}}line3
                line */
                class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "\t",
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            $"""

            {"\t"}/* multi
            {"\t"}{"\t"}line1
            {"\t"}{"\t"}{"\t"}line2
            {"\t"}{"\t"}line3
            {"\t"}line */
            {"\t"}
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_complex_multiline_comment_and_deindent_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                $$"""

                /* multi
                {{"\t"}}line1
                {{"\t"}}{{"\t"}}line2
                {{"\t"}}line3
                line */
                class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "\t",
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            $"""

            {"\t"}/* multi
            {"\t"}{"\t"}line1
            {"\t"}{"\t"}{"\t"}line2
            {"\t"}{"\t"}line3
            {"\t"}line */
            {"\t"}
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_complex_multiline_comment_with_deindented_part_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                $$"""

                {{"\t"}}/* multi
                {{"\t"}}{{"\t"}}line1
                {{"\t"}}{{"\t"}}{{"\t"}}line2
                {{"\t"}}{{"\t"}}line3
                deindented
                {{"\t"}}line */
                {{"\t"}}class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "\t\t",
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            $"""

            {"\t"}{"\t"}/* multi
            {"\t"}{"\t"}{"\t"}line1
            {"\t"}{"\t"}{"\t"}{"\t"}line2
            {"\t"}{"\t"}{"\t"}line3
            {"\t"}deindented
            {"\t"}{"\t"}line */
            {"\t"}{"\t"}
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_complex_multiline_comment_with_deindented_part_and_deindent_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                $$"""

                {{"\t"}}/* multi
                {{"\t"}}{{"\t"}}line1
                {{"\t"}}{{"\t"}}{{"\t"}}line2
                {{"\t"}}{{"\t"}}line3
                deindented
                {{"\t"}}line */
                {{"\t"}}class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: string.Empty,
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            $"""

            /* multi
            {"\t"}line1
            {"\t"}{"\t"}line2
            {"\t"}line3
            deindented
            line */
            
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_chaining_multiline_comments_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                $$"""

                /* multi
                {{"\t"}}line1 */ /* line2
                {{"\t"}}line3
                line */
                class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "\t",
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            $"""

            {"\t"}/* multi
            {"\t"}{"\t"}line1 */ /* line2
            {"\t"}{"\t"}line3
            {"\t"}line */
            {"\t"}
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_chaining_multiline_and_simple_comments_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                $$"""

                /* multi
                {{"\t"}}line1 */ // Comment
                class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "\t",
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            $"""

            {"\t"}/* multi
            {"\t"}{"\t"}line1 */ // Comment
            {"\t"}
            """
        );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_complex_multiline_comment_and_mixed_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                $$"""

                /* multi
                    line1
                    {{"\t"}} line2
                {{"\t"}}line3
                line */
                class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "    ",
                    indentStyle: IndentStyle.Space,
                    indentSize: 4,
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
    public async Task ReformatLeadingTrivia_reformats_when_complex_multiline_comment_and_mixed_style_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                $$"""

                /* multi
                    line1
                    {{"\t"}} line2
                {{"\t"}}line3
                line */
                class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            node.AsSyntaxNodeOrToken()
                .ReformatLeadingTrivia(
                    expectedIndentation: "\t",
                    indentStyle: IndentStyle.Tab,
                    indentSize: 4,
                    newLine: SyntaxFactory.EndOfLine("\n"),
                    CancellationToken.None
                );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();
        await Assert.That(triviaAsString).IsEqualTo(
            $"""

            {"\t"}/* multi
            {"\t"}{"\t"}line1
            {"\t"}{"\t"}{"\t"} line2
            {"\t"}{"\t"}line3
            {"\t"}line */
            {"\t"}
            """
        );
    }

    [Test]
    public async Task Trim_trims_whitespaces_and_new_lines()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static string MethodUnderTest()
                           
                           
                        // Simple comment
                           
                           
                        => // Simple comment 
                        string.Empty;
                }
                """
            );

        ArrowExpressionClauseSyntax body = node.ExpressionBody ?? throw new UnreachableException();

        SyntaxTriviaList resultTrivia = body.ArrowToken.LeadingTrivia.Trim();

        await Assert.That(resultTrivia.ToFullString()).IsEqualTo("// Simple comment");
    }

    [Test]
    public async Task ConcatTrivia_concatenates_nothing_with_simple_comment()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static string MethodUnderTest()
                => // Simple comment 
                        string.Empty;
                }
                """
            );

        ArrowExpressionClauseSyntax body = node.ExpressionBody ?? throw new UnreachableException();

        SyntaxTriviaList resultTrivia =
            body.ArrowToken.LeadingTrivia.ConcatTrivia(
                body.ArrowToken.TrailingTrivia,
                SyntaxFactory.EndOfLine("\n")
            );

        await Assert.That(resultTrivia.ToFullString()).IsEqualTo(
            """
            // Simple comment 
            
            """
        );
    }

    [Test]
    public async Task ConcatTrivia_concatenates_noting_with_multiline_comment()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static string MethodUnderTest()
                => /* multi
                            line */ 
                        string.Empty;
                }
                """
            );

        ArrowExpressionClauseSyntax body = node.ExpressionBody ?? throw new UnreachableException();

        SyntaxTriviaList resultTrivia =
            body.ArrowToken.LeadingTrivia.ConcatTrivia(
                body.ArrowToken.TrailingTrivia,
                SyntaxFactory.EndOfLine("\n")
            );

        await Assert.That(resultTrivia.ToFullString()).IsEqualTo(
            """
            /* multi
                        line */
            
            """
        );
    }

    [Test]
    public async Task ConcatTrivia_concatenates_whitespaces_with_simple_comment()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static string MethodUnderTest()
                        => // Simple comment 
                        string.Empty;
                }
                """
            );

        ArrowExpressionClauseSyntax body = node.ExpressionBody ?? throw new UnreachableException();

        SyntaxTriviaList resultTrivia =
            body.ArrowToken.LeadingTrivia.ConcatTrivia(
                body.ArrowToken.TrailingTrivia,
                SyntaxFactory.EndOfLine("\n")
            );

        await Assert.That(resultTrivia.ToFullString()).IsEqualTo(
            """
            // Simple comment 
                    
            """
        );
    }

    [Test]
    public async Task ConcatTrivia_concatenates_whitespaces_with_multiline_comment()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static string MethodUnderTest()
                        => /* multi
                            line */ 
                        string.Empty;
                }
                """
            );

        ArrowExpressionClauseSyntax body = node.ExpressionBody ?? throw new UnreachableException();

        SyntaxTriviaList resultTrivia =
            body.ArrowToken.LeadingTrivia.ConcatTrivia(
                body.ArrowToken.TrailingTrivia,
                SyntaxFactory.EndOfLine("\n")
            );

        await Assert.That(resultTrivia.ToFullString()).IsEqualTo(
            """
            /* multi
                        line */
                    
            """
        );
    }

    [Test]
    public async Task ConcatTrivia_concatenates_simple_comment_with_multiline_comment()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static string MethodUnderTest()
                        // Arrow leading comment
                        => 
                        /* multi
                            line */ 
                        string.Empty;
                }
                """
            );

        ArrowExpressionClauseSyntax body = node.ExpressionBody ?? throw new UnreachableException();

        SyntaxTriviaList resultTrivia =
            body.ArrowToken.LeadingTrivia.ConcatTrivia(
                body.Expression.GetLeadingTrivia(),
                SyntaxFactory.EndOfLine("\n")
            );

        await Assert.That(resultTrivia.ToFullString()).IsEqualTo(
            """
                    // Arrow leading comment
            /* multi
                        line */
                    
            """
        );
    }

    [Test]
    public async Task ConcatTrivia_concatenates_multiline_comment_with_multiline_comment()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static string MethodUnderTest()
                        /* multi1
                        line1 */ 
                        => 
                        /* multi
                            line */ 
                        string.Empty;
                }
                """
            );

        ArrowExpressionClauseSyntax body = node.ExpressionBody ?? throw new UnreachableException();

        SyntaxTriviaList resultTrivia =
            body.ArrowToken.LeadingTrivia.ConcatTrivia(
                body.Expression.GetLeadingTrivia(),
                SyntaxFactory.EndOfLine("\n")
            );

        await Assert.That(resultTrivia.ToFullString()).IsEqualTo(
            """
                    /* multi1
                    line1 */ 
            /* multi
                        line */
                    
            """
        );
    }

    [Test]
    public async Task ConcatTrivia_concatenates_multiline_no_spaces_comment_with_multiline_comment()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static string MethodUnderTest()
                        /* multi1
                        line1 */=> 
                        /* multi
                            line */ 
                        string.Empty;
                }
                """
            );

        ArrowExpressionClauseSyntax body = node.ExpressionBody ?? throw new UnreachableException();

        SyntaxTriviaList resultTrivia =
            body.ArrowToken.LeadingTrivia.ConcatTrivia(
                body.Expression.GetLeadingTrivia(),
                SyntaxFactory.EndOfLine("\n")
            );

        await Assert.That(resultTrivia.ToFullString()).IsEqualTo(
            """
                    /* multi1
                    line1 */
            /* multi
                        line */
            
            """
        );
    }

    [Test]
    public async Task ConcatTrivia_concatenates_multiline_and_spaces_comment_with_multiline_comment()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static string MethodUnderTest()
                        /* multi1
                        line1 */ => 
                        /* multi
                            line */ 
                        string.Empty;
                }
                """
            );

        ArrowExpressionClauseSyntax body = node.ExpressionBody ?? throw new UnreachableException();

        SyntaxTriviaList resultTrivia =
            body.ArrowToken.LeadingTrivia.ConcatTrivia(
                body.Expression.GetLeadingTrivia(),
                SyntaxFactory.EndOfLine("\n")
            );

        await Assert.That(resultTrivia.ToFullString()).IsEqualTo(
            """
                    /* multi1
                    line1 */
            /* multi
                        line */
             
            """
        );
    }

    [Test]
    public async Task ConcatTrivia_concatenates_multiline_no_spaces_comment_with_simple_comment()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static string MethodUnderTest()
                        /* multi1
                        line1 */=> 
                        // Simple comment
                        string.Empty;
                }
                """
            );

        ArrowExpressionClauseSyntax body = node.ExpressionBody ?? throw new UnreachableException();

        SyntaxTriviaList resultTrivia =
            body.ArrowToken.LeadingTrivia.ConcatTrivia(
                body.Expression.GetLeadingTrivia(),
                SyntaxFactory.EndOfLine("\n")
            );

        await Assert.That(resultTrivia.ToFullString()).IsEqualTo(
            """
                    /* multi1
                    line1 */
            // Simple comment

            """
        );
    }

    [Test]
    public async Task ConcatTrivia_concatenates_multiline_spaces_comment_with_simple_comment()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    private static string MethodUnderTest()
                        /* multi1
                        line1 */ => 
                        // Simple comment
                        string.Empty;
                }
                """
            );

        ArrowExpressionClauseSyntax body = node.ExpressionBody ?? throw new UnreachableException();

        SyntaxTriviaList resultTrivia =
            body.ArrowToken.LeadingTrivia.ConcatTrivia(
                body.Expression.GetLeadingTrivia(),
                SyntaxFactory.EndOfLine("\n")
            );

        await Assert.That(resultTrivia.ToFullString()).IsEqualTo(
            """
                    /* multi1
                    line1 */
            // Simple comment
             
            """
        );
    }

}

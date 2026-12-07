using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Formatting;

public sealed class GapTriviaTests
{
    [Test]
    public async Task ReformatBoundaryTrivia_preserves_grouping_whitespace_while_normalizing_owned_eols()
    {
#pragma warning disable ASCA0001
        BlockSyntax body =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                "class C\n" +
                "{\n" +
                "    void M()\n" +
                "    {\n" +
                "System.Console.WriteLine(1);\r\n" +
                " \t\r\n" +
                "// next\r\n" +
                "  \r\n" +
                "return;\n" +
                "}\n" +
                "}"
            ).Body!;
#pragma warning restore ASCA0001

        (
            SyntaxTriviaList trailing,
            _,
            SyntaxTriviaList leading,
            _
        )
            = ReformatBoundary(
                body.Statements[1],
                BoundaryLayout.BetweenStatements(indentCount: 2),
                new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Lf),
                SyntaxFactory.LineFeed,
                CancellationToken.None
            );

        await Assert
            .That(trailing.ToFullString() + leading.ToFullString())
            .IsEqualTo(
                """

                 	
                        // next
                  
                        
                """
            );
    }

    // Escaped: exact line endings are the subject.
    [Test]
    public async Task ReformatBoundaryTrivia_normalizes_final_whitespace_run_eols_at_file_end()
    {
        CompilationUnitSyntax root = CSharpSyntaxTree.ParseText("class A { }\r\n// EOF\r\n").GetCompilationUnitRoot();

        (
            SyntaxTriviaList trailing,
            _,
            SyntaxTriviaList leading,
            _
        )
            = ReformatBoundary(
                root.EndOfFileToken,
                BoundaryLayout.FileEnd(indentCount: 0),
                new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Lf),
                SyntaxFactory.LineFeed,
                CancellationToken.None
            );

        await Assert
            .That(trailing.ToFullString() + leading.ToFullString())
            .IsEqualTo("\n// EOF\n");
    }

    [Test]
    public async Task ReformatBoundaryTrivia_uses_distinct_comment_and_token_baselines()
    {
#pragma warning disable ASCA0001
        BlockSyntax body =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                "class C\n" +
                "{\n" +
                "    void M()\n" +
                "    {\n" +
                "\n" +
                "/* end\r\n" +
                " detail */\n" +
                "\n" +
                "}\n" +
                "}"
            ).Body!;
#pragma warning restore ASCA0001

        (
            SyntaxTriviaList trailing,
            _,
            SyntaxTriviaList leading,
            _
        )
            = ReformatBoundary(
                body.CloseBraceToken,
                BoundaryLayout.EmptyBlock(codeIndent: 1, commentIndent: 2, breakRequired: true),
                new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Lf),
                SyntaxFactory.LineFeed,
                CancellationToken.None
            );

#pragma warning disable ASCA0001
        await Assert.That(trailing.ToFullString() + leading.ToFullString())
            .IsEqualTo(
                "\n" +
                "        /* end\r\n" +
                "         detail */\n" +
                "    "
            );
#pragma warning restore ASCA0001
    }

    [Test]
    public async Task ReformatBoundaryTrivia_keeps_only_interior_directive_partitions()
    {
#pragma warning disable ASCA0001
        BlockSyntax body =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                "class C\n" +
                "{\n" +
                "    void M()\n" +
                "    {\n" +
                "\n" +
                " \t#region Empty \r\n" +
                " \t\n" +
                "\n" +
                "  #endregion  \r\n" +
                "\n" +
                "}\n" +
                "}"
            ).Body!;
#pragma warning restore ASCA0001

        (
            SyntaxTriviaList trailing,
            _,
            SyntaxTriviaList leading,
            _
        )
            = ReformatBoundary(
                body.CloseBraceToken,
                BoundaryLayout.EmptyBlock(codeIndent: 1, commentIndent: 2, breakRequired: true),
                new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Lf),
                SyntaxFactory.LineFeed,
                CancellationToken.None
            );

#pragma warning disable ASCA0001
        await Assert.That(trailing.ToFullString() + leading.ToFullString())
            .IsEqualTo(
                "\n" +
                " \t#region Empty \r\n" +
                " \t\n" +
                "\n" +
                "  #endregion  \r\n" +
                "    "
            );
#pragma warning restore ASCA0001
    }

    [Test]
    public async Task ReformatBoundaryTrivia_aligns_guarding_comma_comments_with_supplied_baseline()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M(
                        int first
                /* separator
                  nested */ , int second
                    ) { }
                }
                """
            );

        (
            SyntaxTriviaList trailing,
            _,
            SyntaxTriviaList leading,
            _
        )
            = ReformatBoundary(
                following:
                    node.ParameterList
                        .Parameters
                        .GetSeparator(0),
                layout: BoundaryLayout.Attached(indentCount: 2, breakRequired: false),
                options: new FormattingOptions(120, IndentStyle.Space, 3, EndOfLine.Infer),
                newLine: SyntaxFactory.EndOfLine("\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert
            .That(trailing.ToFullString() + leading.ToFullString())
            .IsEqualTo(
                """

                      /* separator
                        nested */
                      
                """
            );
    }

    [Test]
    public async Task ReformatBoundaryTrivia_preserves_directive_line_prefixes_and_mixed_endings_with_symbol()
    {
#pragma warning disable ASCA0001
        SyntaxTree syntaxTree =
            CSharpSyntaxTree.ParseText(
                "class C\n" +
                "{\n" +
                "    void M()\n" +
                "\n" +
                " \t#if FIRST  // choice\r\n" +
                "\n" +
                " // active\n" +
                "\n" +
                "  #else \r\n" +
                "  disabled\r\n" +
                "\n" +
                " \t#endif  \r\n" +
                "\n" +
                "{ }\n" +
                "}",
                new CSharpParseOptions(preprocessorSymbols: ["FIRST"])
            );
#pragma warning restore ASCA0001

        MethodDeclarationSyntax node = syntaxTree.FindFirst<MethodDeclarationSyntax>();

        (
            SyntaxTriviaList trailing,
            _,
            SyntaxTriviaList leading,
            _
        )
            = ReformatBoundary(
                following: node.Body,
                layout: BoundaryLayout.Structural(indentCount: 1, breakRequired: false),
                options: new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Lf),
                newLine: SyntaxFactory.EndOfLine("\n"),
                cancellationToken: CancellationToken.None
            );

#pragma warning disable ASCA0001
        await Assert
            .That(
                trailing.ToFullString() + leading.ToFullString()
            )
            .IsEqualTo(
                "\n" +
                " \t#if FIRST  // choice\r\n" +
                "    // active\n" +
                "  #else \r\n" +
                "  disabled\r\n" +
                "\n" +
                " \t#endif  \r\n" +
                "    "
            );
#pragma warning restore ASCA0001
    }

    [Test]
    public async Task ReformatLeadingTrivia_deindents_partial_tabs_and_clamps_at_column_zero()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                	  /* outer
                		 nested
                	near
                 clamp
                zero
                	  */
                	  class C { }
                """
            );

        (SyntaxTriviaList trivia, bool changed) =
            ReformatLeading(
                node,
                options: new FormattingOptions(120, IndentStyle.Tab, 3, EndOfLine.Infer),
                indentCount: 1,
                newLine: SyntaxFactory.EndOfLine("\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(changed).IsTrue();

        await Assert.That(trivia.ToFullString())
            .IsEqualTo(
                """
                	/* outer
                	  nested
                 near
                clamp
                zero
                	*/
                	
                """
            );
    }

    [Test]
    public async Task ReformatLeadingTrivia_shifts_custom_tab_width_preserving_remainder_spaces()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                 /* outer
                	 nested
                		  deeper
                  */
                 class C { }
                """
            );

        (SyntaxTriviaList trivia, bool changed) =
            ReformatLeading(
                node,
                options: new FormattingOptions(120, IndentStyle.Tab, 3, EndOfLine.Infer),
                indentCount: 2,
                newLine: SyntaxFactory.EndOfLine("\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(changed).IsTrue();

        await Assert.That(trivia.ToFullString())
            .IsEqualTo(
                """
                		/* outer
                			nested
                				 deeper
                		 */
                		
                """
            );
    }

    [Test]
    public async Task ReformatLeadingTrivia_preserves_internal_endings_blank_lines_and_nonleading_tabs_while_shifting()
    {
#pragma warning disable ASCA0001
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                " /* outer\r\n" +
                "\t text\tinside\r\n" +
                "\r" +
                " \t \n" +
                "  end\t*/\n" +
                " class C { }"
            );
#pragma warning restore ASCA0001

        (SyntaxTriviaList trivia, bool changed) =
            ReformatLeading(
                node,
                options: new FormattingOptions(120, IndentStyle.Space, 3, EndOfLine.Lf),
                indentCount: 2,
                newLine: SyntaxFactory.EndOfLine("\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(changed).IsTrue();

#pragma warning disable ASCA0001
        await Assert.That(trivia.ToFullString()).IsEqualTo(
            "      /* outer\r\n" +
            "         text\tinside\r\n" +
            "\r" +
            " \t \n" +
            "       end\t*/\n" +
            "      "
        );
#pragma warning restore ASCA0001
    }

    [Test]
    public async Task ReformatLeadingTrivia_preserves_interiors_when_equal_visual_width_prefix_changes_to_tabs()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                   /* outer
                     nested
                	  mixed
                   */
                   class C { }
                """
            );

        (SyntaxTriviaList trivia, bool changed) =
            ReformatLeading(
                node,
                options: new FormattingOptions(120, IndentStyle.Tab, 3, EndOfLine.Infer),
                indentCount: 1,
                newLine: SyntaxFactory.EndOfLine("\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(changed).IsTrue();

        await Assert.That(trivia.ToFullString())
            .IsEqualTo(
                """
                	/* outer
                     nested
                	  mixed
                   */
                	
                """
            );
    }

    [Test]
    public async Task ReformatLeadingTrivia_preserves_interior_indentation_when_first_line_is_correct()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                	/* outer
                     spaces
                 	 mixed
                */
                	class C { }
                """
            );

        (SyntaxTriviaList trivia, bool changed) =
            ReformatLeading(
                node,
                options: new FormattingOptions(120, IndentStyle.Tab, 3, EndOfLine.Infer),
                indentCount: 1,
                newLine: SyntaxFactory.EndOfLine("\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(changed).IsFalse();

        await Assert.That(trivia.ToFullString())
            .IsEqualTo(
                node.GetLeadingTrivia().ToFullString()
            );
    }

    [Test]
    public async Task ReformatBoundaryTrivia_shifts_adjacent_standalone_comment_sequence_uniformly()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M() /* trailing
                 untouched */ /* also trailing
                	unchanged */

                 /* first */ /* second
                   nested */ /* third
                	 deeper
                 end */ // last
                 { }
                }
                """
            );

        (
            SyntaxTriviaList trailing,
            bool trailingChanged,
            SyntaxTriviaList leading,
            bool leadingChanged
        )
            = ReformatBoundary(
                following: node.Body,
                layout: BoundaryLayout.Structural(indentCount: 1, breakRequired: false),
                options: new FormattingOptions(120, IndentStyle.Space, 3, EndOfLine.Infer),
                newLine: SyntaxFactory.EndOfLine("\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(trailingChanged).IsFalse();

        await Assert.That(trailing.ToFullString())
            .IsEqualTo(
                node.ParameterList
                    .CloseParenToken
                    .TrailingTrivia
                    .ToFullString()
            );

        await Assert.That(leadingChanged).IsTrue();

        await Assert.That(leading.ToFullString())
            .IsEqualTo(
                """
                   /* first */ /* second
                     nested */ /* third
                      deeper
                   end */ // last
                   
                """
            );
    }

    [Test]
    public async Task ReformatLeadingTrivia_corrects_equal_length_space_indentation_to_tabs()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                 // exterior
                 class C { }
                """
            );

        (SyntaxTriviaList trivia, bool changed) =
            ReformatLeading(
                node,
                options: new FormattingOptions(120, IndentStyle.Tab, 4, EndOfLine.Infer),
                indentCount: 1,
                newLine: SyntaxFactory.EndOfLine("\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(changed).IsTrue();

        await Assert.That(trivia.ToFullString())
            .IsEqualTo(
                """
                	// exterior
                	
                """
            );
    }

    [Test]
    public async Task ReformatLeadingTrivia_corrects_equal_length_final_tab_indentation_to_spaces()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                 /* exterior */	class C { }
                """
            );

        (SyntaxTriviaList trivia, bool changed) =
            ReformatLeading(
                node,
                options: new FormattingOptions(120, IndentStyle.Space, 1, EndOfLine.Infer),
                indentCount: 1,
                newLine: SyntaxFactory.EndOfLine("\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(changed).IsTrue();

        await Assert.That(trivia.ToFullString())
            .IsEqualTo(
                """
                 /* exterior */
                 
                """
            );
    }

    [Test]
    public async Task
        ReformatLeadingTrivia_preserves_exterior_gaps_and_disabled_text_and_moves_documentation_as_one_block()
    {
#pragma warning disable ASCA0001
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                "\n" +
                "\n" +
                "#if false\r\n" +
                "  disabled\r\n" +
                "\n" +
                "\t text\r" +
                "#endif\n" +
                "\n" +
                "/* exterior\r\n" +
                "\t keep\r\n" +
                "\n" +
                " end */\n" +
                "\n" +
                "/// <summary>\r\n" +
                "/// Keep documentation.\r\n" +
                "/// </summary>\r\n" +
                "class C { }"
            );
#pragma warning restore ASCA0001

        FormattingOptions options = new(120, IndentStyle.Space, 4, EndOfLine.CrLf);

        (SyntaxTriviaList trivia, bool changed) =
            ReformatLeading(
                node,
                options: options,
                indentCount: 1,
                newLine: SyntaxFactory.EndOfLine("\r\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(changed).IsTrue();

#pragma warning disable ASCA0001
        await Assert.That(trivia.ToFullString()).IsEqualTo(
            "\n" +
            "\n" +
            "#if false\r\n" +
            "  disabled\r\n" +
            "\n" +
            "\t text\r" +
            "#endif\n" +
            "\n" +
            "    /* exterior\r\n" +
            "         keep\r\n" +
            "\n" +
            "     end */\n" +
            "\n" +
            "    /// <summary>\r\n" +
            "    /// Keep documentation.\r\n" +
            "    /// </summary>\r\n" +
            "    "
        );
#pragma warning restore ASCA0001

        ClassDeclarationSyntax formatted =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                node.WithLeadingTrivia(trivia).ToFullString()
            );

        (_, bool changedAgain) =
            ReformatLeading(
                formatted,
                options: options,
                indentCount: 1,
                newLine: SyntaxFactory.EndOfLine("\r\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(changedAgain).IsFalse();
    }

    // Escaped: an LF inserted directly after a bare CR would read back as one CRLF.
    [Test]
    public async Task EnsureBoundaryBlankLines_replaces_bare_cr_and_inserted_break_with_supplied_ending()
    {
#pragma warning disable ASCA0001
        SyntaxTree tree =
            CSharpSyntaxTree.ParseText(
                "class A { }\n" +
                "\n" +
                "class B { }\r" +
                "class C { }\n"
            );
#pragma warning restore ASCA0001

        ClassDeclarationSyntax[] classes =
            [
                .. tree.GetRoot()
                    .DescendantNodes()
                    .OfType<ClassDeclarationSyntax>()
            ];

        (
            SyntaxTriviaList trailing,
            SyntaxTriviaList leading
        )
            = EnsureBlankLines(
                classes[2].GetFirstToken(),
                SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        await Assert
            .That(trailing.ToFullString() + leading.ToFullString())
            .IsEqualTo("\n\n");
    }

    // Escaped: an LF inserted directly after a directive's own bare CR would read back as one CRLF.
    [Test]
    public async Task EnsureBoundaryBlankLines_replaces_directive_bare_cr_next_to_inserted_break_with_supplied_ending()
    {
#pragma warning disable ASCA0001
        SyntaxTree tree =
            CSharpSyntaxTree.ParseText(
                "class C\n" +
                "{\n" +
                "    void A()\n" +
                "    {\n" +
                "    }\n" +
                "    #region R\r" +
                "    int b;\n" +
                "    #endregion\n" +
                "}\n"
            );
#pragma warning restore ASCA0001

        MethodDeclarationSyntax method =
            tree.GetRoot()
                .DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .Single();

        FieldDeclarationSyntax field =
            tree.GetRoot()
                .DescendantNodes()
                .OfType<FieldDeclarationSyntax>()
                .Single();

        (
            SyntaxTriviaList trailing,
            SyntaxTriviaList leading
        )
            = EnsureBlankLines(
                field.GetFirstToken(),
                SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

#pragma warning disable ASCA0001
        await Assert.That(trailing.ToFullString() + leading.ToFullString()).IsEqualTo(
            "\n" +
            "\n" +
            "    #region R\n" +
            "\n" +
            "    "
        );
#pragma warning restore ASCA0001
    }

    // Escaped: a preserved LF after a documentation comment's own bare CR would read back as one CRLF.
    [Test]
    public async Task ReformatBoundaryTrivia_replaces_documentation_comment_bare_cr_before_preserved_blank_line()
    {
#pragma warning disable ASCA0001
        BlockSyntax body =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                "class C\n" +
                "{\n" +
                "    void M()\n" +
                "    {\n" +
                "        int a = 0;\n" +
                "        /// <summary>B</summary>\r" +
                "\r" +
                "        int b = 1;\n" +
                "    }\n" +
                "}"
            ).Body!;
#pragma warning restore ASCA0001

        (
            SyntaxTriviaList trailing,
            _,
            SyntaxTriviaList leading,
            _
        )
            = ReformatBoundary(
                body.Statements[1],
                BoundaryLayout.BetweenStatements(indentCount: 2),
                new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Lf),
                SyntaxFactory.LineFeed,
                CancellationToken.None
            );

        // Shown escaped so a failure names the exact line endings.
        string escaped = (trailing.ToFullString() + leading.ToFullString()).Replace("\r", "\\r").Replace("\n", "\\n");

        await Assert.That(escaped)
            .IsEqualTo("\\n        /// <summary>B</summary>\\n\\n        ");
    }

    [Test]
    public async Task ReformatLeadingTrivia_moves_multiline_documentation_comment_as_one_block()
    {
#pragma warning disable ASCA0001
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                "/**\n" +
                " * <summary>Hi</summary>\n" +
                " */\n" +
                "class C { }"
            );
#pragma warning restore ASCA0001

        FormattingOptions options = new(120, IndentStyle.Space, 4, EndOfLine.Lf);

        (SyntaxTriviaList trivia, bool changed) =
            ReformatLeading(
                node,
                options: options,
                indentCount: 1,
                newLine: SyntaxFactory.EndOfLine("\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(changed).IsTrue();

#pragma warning disable ASCA0001
        await Assert.That(trivia.ToFullString()).IsEqualTo(
            "    /**\n" +
            "     * <summary>Hi</summary>\n" +
            "     */\n" +
            "    "
        );
#pragma warning restore ASCA0001

        ClassDeclarationSyntax formatted =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                node.WithLeadingTrivia(trivia).ToFullString()
            );

        (_, bool changedAgain) =
            ReformatLeading(
                formatted,
                options: options,
                indentCount: 1,
                newLine: SyntaxFactory.EndOfLine("\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(changedAgain).IsFalse();
    }

    [Test]
    public async Task ReformatLeadingTrivia_moves_documentation_lines_split_by_unicode_line_breaks_as_one_block()
    {
#pragma warning disable ASCA0001
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                "/// <summary>\u2028/// Text.\u0085/// </summary>\n" +
                "class C { }"
            );
#pragma warning restore ASCA0001

        FormattingOptions options = new(120, IndentStyle.Space, 4, EndOfLine.Lf);

        (SyntaxTriviaList trivia, bool changed) =
            ReformatLeading(
                node,
                options: options,
                indentCount: 1,
                newLine: SyntaxFactory.EndOfLine("\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(changed).IsTrue();

#pragma warning disable ASCA0001
        await Assert.That(trivia.ToFullString()).IsEqualTo(
            "    /// <summary>\u2028    /// Text.\u0085    /// </summary>\n" +
            "    "
        );
#pragma warning restore ASCA0001

        ClassDeclarationSyntax formatted =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                node.WithLeadingTrivia(trivia).ToFullString()
            );

        (_, bool changedAgain) =
            ReformatLeading(
                formatted,
                options: options,
                indentCount: 1,
                newLine: SyntaxFactory.EndOfLine("\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(changedAgain).IsFalse();
    }

    [Test]
    public async Task ReformatBoundaryTrivia_preserves_comment_owners_and_is_stable()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M()  /* header */ // tail

                /* body

                 untouched */

                { }
                }
                """
            );

        SyntaxToken previous = node.ParameterList.CloseParenToken;
        FormattingOptions options = new(120, IndentStyle.Space, 4, EndOfLine.Infer);

        (
            SyntaxTriviaList trailing,
            bool trailingChanged,
            SyntaxTriviaList leading,
            bool leadingChanged
        )
            = ReformatBoundary(
                following: node.Body,
                layout: BoundaryLayout.Structural(indentCount: 1, breakRequired: false),
                options: options,
                newLine: SyntaxFactory.EndOfLine("\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(trailingChanged).IsFalse();
        await Assert.That(leadingChanged).IsTrue();

        await Assert.That(trailing.ToFullString())
            .IsEqualTo(
                """
                  /* header */ // tail

                """
            );

        await Assert.That(leading.ToFullString())
            .IsEqualTo(
                """
                    /* body

                     untouched */
                    
                """
            );

        MethodDeclarationSyntax formatted =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                
                """
                + node
                    .WithParameterList(
                        node.ParameterList
                            .WithCloseParenToken(
                                previous.WithTrailingTrivia(trailing)
                            )
                    )
                    .WithBody(
                        node.Body
                            !.WithLeadingTrivia(leading)
                    )
                    .ToFullString()
                + """

                    }
                    """
            );

        (
            _,
            bool trailingChangedAgain,
            _,
            bool leadingChangedAgain
        )
            = ReformatBoundary(
                following: formatted.Body,
                layout: BoundaryLayout.Structural(indentCount: 1, breakRequired: false),
                options: options,
                newLine: SyntaxFactory.EndOfLine("\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(trailingChangedAgain).IsFalse();
        await Assert.That(leadingChangedAgain).IsFalse();
    }

    [Test]
    public async Task ReformatBoundaryTrivia_preserves_disabled_text_and_directive_endings_with_symbol()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree
                .ParseText(
                    """
                    class C
                    {
                        void M()

                    #if FIRST

                    // first

                    #else

                     /* alternate */

                    #endif

                    { }
                    }
                    """,
                    new CSharpParseOptions(preprocessorSymbols: ["FIRST"])
                )
                .FindFirst<MethodDeclarationSyntax>();

        (
            SyntaxTriviaList trailing,
            _,
            SyntaxTriviaList leading,
            bool leadingChanged
        )
            = ReformatBoundary(
                following: node.Body,
                layout: BoundaryLayout.Structural(indentCount: 1, breakRequired: false),
                options: new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Infer),
                newLine: SyntaxFactory.EndOfLine("\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(leadingChanged).IsTrue();
        await Assert.That(trailing.ToFullString()).IsEqualTo("\n");

        await Assert.That(leading.ToFullString())
            .IsEqualTo(
                """
                #if FIRST
                    // first
                #else

                 /* alternate */

                #endif
                    
                """
            );
    }

    [Test]
    public async Task ReformatBoundaryTrivia_preserves_disabled_text_and_directive_endings_without_symbol()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M()

                #if FIRST

                // first

                #else

                 /* alternate */

                #endif

                { }
                }
                """
            );

        (
            SyntaxTriviaList trailing,
            _,
            SyntaxTriviaList leading,
            bool leadingChanged
        )
            = ReformatBoundary(
                following: node.Body,
                layout: BoundaryLayout.Structural(indentCount: 1, breakRequired: false),
                options: new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Infer),
                newLine: SyntaxFactory.EndOfLine("\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(leadingChanged).IsTrue();
        await Assert.That(trailing.ToFullString()).IsEqualTo("\n");

        await Assert.That(leading.ToFullString())
            .IsEqualTo(
                """
                #if FIRST

                // first

                #else
                    /* alternate */
                #endif
                    
                """
            );
    }

    [Test]
    public async Task ReformatBoundaryTrivia_preserves_mixed_comment_endings_when_normalizing_owned_endings()
    {
#pragma warning disable ASCA0001
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                "class C\n" +
                "{\n" +
                "    void M() /* header\r\n" +
                "\t keep\r" +
                " end */\n" +
                "\n" +
                "/* body\r\n" +
                "\n" +
                "\t keep */\r" +
                "{ }\n" +
                "}"
            );
#pragma warning restore ASCA0001

        (
            SyntaxTriviaList trailing,
            bool trailingChanged,
            SyntaxTriviaList leading,
            bool leadingChanged
        )
            = ReformatBoundary(
                following: node.Body,
                layout: BoundaryLayout.Structural(indentCount: 1, breakRequired: false),
                options: new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.CrLf),
                newLine: SyntaxFactory.EndOfLine("\r\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(trailingChanged).IsTrue();
        await Assert.That(leadingChanged).IsTrue();

#pragma warning disable ASCA0001
        await Assert.That(trailing.ToFullString()).IsEqualTo(
            " /* header\r\n" +
            "\t keep\r" +
            " end */\r\n"
        );

        await Assert.That(leading.ToFullString()).IsEqualTo(
            "    /* body\r\n" +
            "\n" +
            "         keep */\r\n" +
            "    "
        );
#pragma warning restore ASCA0001
    }

    [Test]
    [Arguments("")]
    [Arguments("   ")]
    [Arguments("\t  ")]
    [Arguments("""/* first */	/* second */""")]
    [Arguments("""   /* first */  /* second */	 """)]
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
        FormattingOptions options = new(120, IndentStyle.Tab, 4, EndOfLine.CrLf);

        (
            SyntaxTriviaList trailing,
            bool trailingChanged,
            SyntaxTriviaList leading,
            bool leadingChanged
        )
            = ReformatBoundary(
                following: following,
                layout: BoundaryLayout.Structural(indentCount: 1, breakRequired: false),
                options: options,
                newLine: SyntaxFactory.EndOfLine("\r\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(trailingChanged).IsFalse();
        await Assert.That(leadingChanged).IsFalse();
        await Assert.That(trailing.ToFullString()).IsEqualTo(previous.TrailingTrivia.ToFullString());

        await Assert.That(leading.ToFullString())
            .IsEqualTo(
                following.GetLeadingTrivia().ToFullString()
            );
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

        FormattingOptions options = new(120, useTabs ? IndentStyle.Tab : IndentStyle.Space, 2, EndOfLine.Infer);

        (
            SyntaxTriviaList trailing,
            bool trailingChanged,
            SyntaxTriviaList leading,
            bool leadingChanged
        )
            = ReformatBoundary(
                following: node.Body,
                layout: BoundaryLayout.Structural(indentCount: 1, breakRequired: false),
                options: options,
                newLine: SyntaxFactory.EndOfLine(lineEnding),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(trailingChanged || leadingChanged).IsTrue();

        await Assert
            .That(
                trailing.ToFullString() + leading.ToFullString()
            )
            .IsEqualTo(lineEnding + (useTabs ? "\t" : "  "));
    }

    [Test]
    public async Task
        ReformatBoundaryTrivia_structural_layout_breaks_after_trailing_multiline_comment_preserving_its_interior()
    {
        MethodDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<MethodDeclarationSyntax>(
                """
                class C
                {
                    void M() /* header
                  exact interior */ { }
                }
                """
            );

        (
            SyntaxTriviaList trailing,
            _,
            SyntaxTriviaList leading,
            _
        )
            = ReformatBoundary(
                following: node.Body,
                layout: BoundaryLayout.Structural(indentCount: 1, breakRequired: false),
                options: new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Infer),
                newLine: SyntaxFactory.LineFeed,
                cancellationToken: CancellationToken.None
            );

        await Assert.That(trailing.ToFullString())
            .IsEqualTo(
                """
                 /* header
                  exact interior */

                """
            );

        await Assert.That(leading.ToFullString()).IsEqualTo("    ");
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

        FormattingOptions options = new(120, IndentStyle.Space, 4, EndOfLine.Infer);

        (
            SyntaxTriviaList trailing,
            bool trailingChanged,
            SyntaxTriviaList leading,
            bool leadingChanged
        )
            = ReformatBoundary(
                following: node.Modifiers[1],
                layout: BoundaryLayout.Structural(indentCount: 2, breakRequired: true),
                options: options,
                newLine: SyntaxFactory.EndOfLine("\n"),
                cancellationToken: CancellationToken.None
            );

        await Assert.That(trailingChanged || leadingChanged).IsTrue();

        await Assert
            .That(trailing.ToFullString() + leading.ToFullString())
            .IsEqualTo(
                """
                  /* first */
                        
                """
            );
    }

    [Test]
    public async Task ReformatLeadingTrivia_returns_not_changed_when_no_leading_trivia()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                class C { }
                """
            );

        (_, bool changed) =
            ReformatLeading(
                node,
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
                """
                class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            ReformatLeading(
                node,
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
                """
                	  class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            ReformatLeading(
                node,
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
                """
                      class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            ReformatLeading(
                node,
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
                """
                	  class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            ReformatLeading(
                node,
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
            ReformatLeading(
                node,
                expectedIndentation: "    ",
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
            ReformatLeading(
                node,
                expectedIndentation: string.Empty,
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
            ReformatLeading(
                node,
                expectedIndentation: "    ",
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
            ReformatLeading(
                node,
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
            ReformatLeading(
                node,
                expectedIndentation: string.Empty,
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
            ReformatLeading(
                node,
                expectedIndentation: "    ",
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
            ReformatLeading(
                node,
                expectedIndentation: "    ",
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
            ReformatLeading(
                node,
                expectedIndentation: "    ",
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
            ReformatLeading(
                node,
                expectedIndentation: "    ",
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
                """

                    /* multi
                    line */
                    
                """
            );
    }

    [Test]
    public async Task
        ReformatLeadingTrivia_reformats_when_wrapping_multiline_comment_with_new_line_and_incorrect_whitespaces()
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
            ReformatLeading(
                node,
                expectedIndentation: "    ",
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
            ReformatLeading(
                node,
                expectedIndentation: "    ",
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
            ReformatLeading(
                node,
                expectedIndentation: "    ",
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
            ReformatLeading(
                node,
                expectedIndentation: "        ",
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
            ReformatLeading(
                node,
                expectedIndentation: string.Empty,
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
            ReformatLeading(
                node,
                expectedIndentation: "    ",
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
            ReformatLeading(
                node,
                expectedIndentation: "    ",
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
                """

                    /* multi
                        line1 */ // Comment
                    
                """
            );
    }

    [Test]
    public async Task
        ReformatLeadingTrivia_reformats_when_different_indentation_for_last_expected_with_no_leading_trivia()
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
            ReformatLeading(
                node.CloseBraceToken,
                expectedIndentation: "        ",
                expectedLastIndentation: "    ",
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
                """
                    
                """
            );
    }

    [Test]
    public async Task
        ReformatLeadingTrivia_reformats_method_body_when_different_indentation_for_last_expected_already_canonical()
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
            ReformatLeading(
                node.Body!.CloseBraceToken,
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
    public async Task
        ReformatLeadingTrivia_reformats_when_different_indentation_for_last_expected_with_leading_complex_trivia()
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
            ReformatLeading(
                node.CloseBraceToken,
                expectedIndentation: "        ",
                expectedLastIndentation: "    ",
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
            ReformatLeading(
                node,
                expectedIndentation: "        ",
                expectedLastIndentation: "    ",
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
            ReformatLeading(
                node,
                expectedIndentation: "        ",
                expectedLastIndentation: "    ",
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
                """
                class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            ReformatLeading(
                node,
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
    public async Task
        ReformatLeadingTrivia_reformats_when_simple_indent_leading_trivia_with_mixed_content_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                	  class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            ReformatLeading(
                node,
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
                """
                	class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            ReformatLeading(
                node,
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
    public async Task
        ReformatLeadingTrivia_reformats_when_simple_deindent_leading_trivia_with_mixed_content_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                	  class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            ReformatLeading(
                node,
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
            ReformatLeading(
                node,
                expectedIndentation: "\t",
                indentStyle: IndentStyle.Tab,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
                """

                	// Comment
                	
                """
            );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_simple_comment_and_deindent_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """
                
                	// Comment
                	class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            ReformatLeading(
                node,
                expectedIndentation: string.Empty,
                indentStyle: IndentStyle.Tab,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
            ReformatLeading(
                node,
                expectedIndentation: "\t",
                indentStyle: IndentStyle.Tab,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
                """

                	/* multi
                	line */
                	
                """
            );
    }

    [Test]
    public async Task ReformatLeadingTrivia_return_not_changed_when_multiline_comment_properly_formatted_for_tab_style()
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
            ReformatLeading(
                node,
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
                """
                
                	/* multi
                	line */
                	class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            ReformatLeading(
                node,
                expectedIndentation: string.Empty,
                indentStyle: IndentStyle.Tab,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
                """

                /* multi
                line */

                """
            );
    }

    [Test]
    public async Task
        ReformatLeadingTrivia_reformats_when_wrapping_multiline_comment_without_whitespaces_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """

                /* multi
                line */class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            ReformatLeading(
                node,
                expectedIndentation: "\t",
                indentStyle: IndentStyle.Tab,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
                """

                	/* multi
                	line */
                	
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
            ReformatLeading(
                node,
                expectedIndentation: "\t",
                indentStyle: IndentStyle.Tab,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
                """

                	/* multi
                	line */
                	
                """
            );
    }

    [Test]
    public async Task
        ReformatLeadingTrivia_reformats_when_wrapping_multiline_comment_without_whitespaces_and_deindnet_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """

                		/* multi
                		line */class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            ReformatLeading(
                node,
                expectedIndentation: "\t",
                indentStyle: IndentStyle.Tab,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
                """

                	/* multi
                	line */
                	
                """
            );
    }

    [Test]
    public async Task
        ReformatLeadingTrivia_reformats_when_wrapping_multiline_comment_with_whitespaces_and_deindent_for_tab_style()
    {
        ClassDeclarationSyntax node =
            CSharpSyntaxTree.ParseFirst<ClassDeclarationSyntax>(
                """

                		/* multi
                		line */  class C { }
                """
            );

        (SyntaxTriviaList triviaList, bool changed) =
            ReformatLeading(
                node,
                expectedIndentation: "\t",
                indentStyle: IndentStyle.Tab,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
                """

                	/* multi
                	line */
                	
                """
            );
    }

    [Test]
    public async Task
        ReformatLeadingTrivia_reformats_when_wrapping_multiline_comment_with_new_line_and_incorrect_indent_for_tab_style()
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
            ReformatLeading(
                node,
                expectedIndentation: "\t",
                indentStyle: IndentStyle.Tab,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
                """

                	/* multi
                	line */
                	
                """
            );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_complex_multiline_comment_for_tab_style()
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
            ReformatLeading(
                node,
                expectedIndentation: "\t",
                indentStyle: IndentStyle.Tab,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
    public async Task ReformatLeadingTrivia_reformats_when_complex_multiline_comment_and_deindent_for_tab_style()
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
            ReformatLeading(
                node,
                expectedIndentation: "\t",
                indentStyle: IndentStyle.Tab,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
    public async Task
        ReformatLeadingTrivia_reformats_when_complex_multiline_comment_with_deindented_part_for_tab_style()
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
            ReformatLeading(
                node,
                expectedIndentation: "\t\t",
                indentStyle: IndentStyle.Tab,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
    public async Task
        ReformatLeadingTrivia_reformats_when_complex_multiline_comment_with_deindented_part_and_deindent_for_tab_style()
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
            ReformatLeading(
                node,
                expectedIndentation: string.Empty,
                indentStyle: IndentStyle.Tab,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
    public async Task ReformatLeadingTrivia_reformats_when_chaining_multiline_comments_for_tab_style()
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
            ReformatLeading(
                node,
                expectedIndentation: "\t",
                indentStyle: IndentStyle.Tab,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
                """

                	/* multi
                		line1 */ /* line2
                		line3
                	line */
                	
                """
            );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_chaining_multiline_and_simple_comments_for_tab_style()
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
            ReformatLeading(
                node,
                expectedIndentation: "\t",
                indentStyle: IndentStyle.Tab,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
                """

                	/* multi
                		line1 */ // Comment
                	
                """
            );
    }

    [Test]
    public async Task ReformatLeadingTrivia_reformats_when_complex_multiline_comment_and_mixed_style()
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
            ReformatLeading(
                node,
                expectedIndentation: "    ",
                indentStyle: IndentStyle.Space,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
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
            ReformatLeading(
                node,
                expectedIndentation: "\t",
                indentStyle: IndentStyle.Tab,
                indentSize: 4,
                newLine: SyntaxFactory.EndOfLine("\n"),
                CancellationToken.None
            );

        string triviaAsString = triviaList.ToFullString();

        await Assert.That(changed).IsTrue();

        await Assert.That(triviaAsString)
            .IsEqualTo(
                """

                	/* multi
                		line1
                			 line2
                		line3
                	line */
                	
                """
            );
    }

    private static
        (
            SyntaxTriviaList TrailingTrivia,
            bool TrailingChanged,
            SyntaxTriviaList LeadingTrivia,
            bool LeadingChanged
        )
        ReformatBoundary(
            SyntaxNodeOrToken following,
            BoundaryLayout layout,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
    {
        GapTable gaps = CreateGaps(following.SyntaxTree!, cancellationToken);
        int index = gaps.IndexOf(FirstToken(following));
        SyntaxTriviaList trailing = gaps.GetGapTrailing(index);
        SyntaxTriviaList leading = gaps.GetLeading(index);

        (
            SyntaxTriviaList newTrailing,
            SyntaxTriviaList newLeading
        )
            = GapTrivia.ReformatBoundary(
                gaps,
                index,
                layout,
                options,
                newLine,
                cancellationToken
            );

        return (
            newTrailing,
            newTrailing.ToFullString()
            != trailing.ToFullString(),
            newLeading,
            newLeading.ToFullString()
            != leading.ToFullString()
        );
    }

    private static
        (
            SyntaxTriviaList Trailing,
            SyntaxTriviaList Leading
        )
        EnsureBlankLines(
            SyntaxToken following,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
    {
        GapTable gaps = CreateGaps(following.SyntaxTree!, cancellationToken);
        int index = gaps.IndexOf(following);

        return GapTrivia.EnsureBlankLines(
            gaps,
            index,
            gaps.GetGapTrailing(index),
            gaps.GetLeading(index),
            newLine,
            cancellationToken
        );
    }

    private static (SyntaxTriviaList Trivia, bool Changed) ReformatLeading(
        SyntaxNodeOrToken part,
        FormattingOptions options,
        uint indentCount,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    ) =>
        ReformatLeading(
            part,
            options.GetIndentation(indentCount),
            options.GetIndentation(indentCount),
            options.IndentStyle,
            options.IndentSize,
            newLine,
            cancellationToken
        );

    private static (SyntaxTriviaList Trivia, bool Changed) ReformatLeading(
        SyntaxNodeOrToken part,
        string expectedIndentation,
        IndentStyle indentStyle,
        uint indentSize,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    ) =>
        ReformatLeading(
            part,
            expectedIndentation,
            expectedIndentation,
            indentStyle,
            indentSize,
            newLine,
            cancellationToken
        );

    private static (SyntaxTriviaList Trivia, bool Changed) ReformatLeading(
        SyntaxNodeOrToken part,
        string expectedIndentation,
        string expectedLastIndentation,
        IndentStyle indentStyle,
        uint indentSize,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    )
    {
        GapTable gaps = CreateGaps(part.SyntaxTree!, cancellationToken);
        int index = gaps.IndexOf(FirstToken(part));
        SyntaxTriviaList original = gaps.GetLeading(index);

        SyntaxTriviaList trivia =
            GapTrivia.ReformatLeadingTrivia(
                gaps,
                index,
                expectedIndentation,
                expectedLastIndentation,
                indentStyle,
                indentSize,
                newLine,
                cancellationToken
            );

        return (
            trivia,
            trivia.ToFullString() != original.ToFullString()
        );
    }

    private static GapTable CreateGaps(SyntaxTree tree, CancellationToken cancellationToken)
    {
        SyntaxNode root = tree.GetRoot(cancellationToken);
        GapTable gaps = new(root, cancellationToken);

        FrozenRegions.Mark(gaps, root, TestSemanticModels.Create(tree), cancellationToken);

        return gaps;
    }

    private static SyntaxToken FirstToken(SyntaxNodeOrToken part) =>
        part.IsToken
            ? part.AsToken()
            : part.AsNode()
                !.GetFirstToken();
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CompilationUnit;

public partial class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(CompilationUnitSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_child_expansion_reconciles_root_spacing_without_broadening_diagnostics() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓namespace N { struct A { } }↑
                struct B { }
                """,
                """
                namespace N
                {
                    struct A { }
                }

                struct B { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(CompilationUnitSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_preserves_multiple_blank_lines_at_all_root_sections_and_file_edges()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.TestState
            .AdditionalReferences
            .Add(
                MetadataReference.CreateFromFile(
                    typeof(StructuralHonestyAnalyzer).Assembly.Location,
                    MetadataReferenceProperties.Assembly.WithAliases(["First", "Second"])
                )
            );

        return test.VerifyAsync(
            """


                ↓extern alias First;


                extern alias Second;


                using System;


                using System.Collections.Generic;


                [assembly: System.CLSCompliant(true)]


                class A { }


                class B { }


            ↑
            """,
            """


            extern alias First;


            extern alias Second;


            using System;


            using System.Collections.Generic;


            [assembly: System.CLSCompliant(true)]


            class A { }


            class B { }



            """
        );
    }

    // Require line breaks within root groups and blank lines between groups.
    // Require blank lines around classes and multiline statements; using directives do not trigger them.
    // Preserve existing larger gaps.
    [Test]
    [
        TestArea(
            typeof(CompilationUnitSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.NoBlankLines
        )
    ]
    public Task Fix_all_root_child_groups_from_single_line()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.TestState
            .AdditionalReferences
            .Add(
                MetadataReference
                    .CreateFromFile(typeof(StructuralHonestyAnalyzer).Assembly.Location)
                    .WithAliases(["First", "Second"])
            );

        return test.VerifyAsync(
            """
                ↓extern alias First; extern alias Second; using FirstNamespace = First::AndreiShenets.CodeAnalysis.CSharp; using SecondNamespace = Second::AndreiShenets.CodeAnalysis.CSharp; [assembly: System.CLSCompliant(true)] [module: System.Security.UnverifiableCode] class A { } class B { }↑
            """,
            """
            extern alias First;
            extern alias Second;

            using FirstNamespace = First::AndreiShenets.CodeAnalysis.CSharp;
            using SecondNamespace = Second::AndreiShenets.CodeAnalysis.CSharp;

            [assembly: System.CLSCompliant(true)]
            [module: System.Security.UnverifiableCode]

            class A { }

            class B { }
            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(CompilationUnitSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.NoBlankLines
        )
    ]
    public Task Fix_adds_section_and_class_gaps_without_separating_multiline_usings()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.TestState
            .AdditionalReferences
            .Add(
                MetadataReference
                    .CreateFromFile(typeof(StructuralHonestyAnalyzer).Assembly.Location)
                    .WithAliases(["First", "Second"])
            );

        return test.VerifyAsync(
            """
            ↓extern alias First;
            extern alias Second;
            using FirstNamespace = First::AndreiShenets.CodeAnalysis.CSharp;
            using SecondNamespace =
                Second::AndreiShenets.CodeAnalysis.CSharp;
            using ThirdNamespace = Second::AndreiShenets.CodeAnalysis.CSharp;
            [assembly: System.CLSCompliant(true)]
            [module: System.Security.UnverifiableCode]
            class A { }
            class B
            {
            }
            class C { }↑
            """,
            """
            extern alias First;
            extern alias Second;

            using FirstNamespace = First::AndreiShenets.CodeAnalysis.CSharp;
            using SecondNamespace =
                Second::AndreiShenets.CodeAnalysis.CSharp;
            using ThirdNamespace = Second::AndreiShenets.CodeAnalysis.CSharp;

            [assembly: System.CLSCompliant(true)]
            [module: System.Security.UnverifiableCode]

            class A { }

            class B
            {
            }

            class C { }
            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(CompilationUnitSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.Directive
        )
    ]
    public Task Fix_after_pragma_restore_leaves_suppressed_region_and_its_boundaries()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        // The fixture's own restore re-enables ASCA0001 under a prepended blanket disable, so the framework's
        // suppression pass does not apply.
        test.TestBehaviors |= TestBehaviors.SkipSuppressionCheck;

        return test.VerifyAsync(
            """
            #pragma warning disable ASCA0001
            class A { }
            #pragma warning restore ASCA0001
            ↓class B{} class C{}↑
            """,
            """
            #pragma warning disable ASCA0001
            class A { }
            #pragma warning restore ASCA0001
            class B { }

            class C { }
            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(ClassDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Directive
        )
    ]
    public Task Fix_after_pragma_restore_inside_a_declaration_formats_the_rest_of_it()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        // The fixture's own restore re-enables ASCA0001 under a prepended blanket disable, so the framework's
        // suppression pass does not apply.
        test.TestBehaviors |= TestBehaviors.SkipSuppressionCheck;

        return test.VerifyAsync(
            """
            #pragma warning disable ASCA0001
            class C
            #pragma warning restore ASCA0001
            ↓{int P=>1;}↑
            """,
            """
            #pragma warning disable ASCA0001
            class C
            #pragma warning restore ASCA0001
            {
                int P => 1;
            }
            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Directive
        )
    ]
    public Task Fix_after_pragma_restore_inside_a_block_formats_the_statements_after_it()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        // The fixture's own restore re-enables ASCA0001 under a prepended blanket disable, so the framework's
        // suppression pass does not apply.
        test.TestBehaviors |= TestBehaviors.SkipSuppressionCheck;

        return test.VerifyAsync(
            """
            class C
            {
                void M()
            #pragma warning disable ASCA0001
                {
                    int x = 1;
            #pragma warning restore ASCA0001
                    ↓int y = 2;
                        int z = 3;
                }↑
            }
            """,
            """
            class C
            {
                void M()
            #pragma warning disable ASCA0001
                {
                    int x = 1;
            #pragma warning restore ASCA0001
                    int y = 2;
                    int z = 3;
                }
            }
            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Directive
        )
    ]
    public Task No_diagnostic_for_suppressed_block_opener_when_the_block_ends_after_the_restore()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest();

        // The fixture's own restore re-enables ASCA0001 under a prepended blanket disable, so the framework's
        // suppression pass does not apply.
        test.TestBehaviors |= TestBehaviors.SkipSuppressionCheck;

        return test.VerifyAsync(
            """
            class C
            {
                void M()
            #pragma warning disable ASCA0001
                    {
                    int x = 1;
            #pragma warning restore ASCA0001
                    int y = 2;
                }
            }
            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(CompilationUnitSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Directive
        )
    ]
    public Task No_diagnostic_for_comment_in_a_suppressed_region_without_code()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest();

        // The fixture's own restore re-enables ASCA0001 under a prepended blanket disable, so the framework's
        // suppression pass does not apply.
        test.TestBehaviors |= TestBehaviors.SkipSuppressionCheck;

        return test.VerifyAsync(
            """
            #pragma warning disable ASCA0001
             // keep
            #pragma warning restore ASCA0001
            class C { }
            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Directive
        )
    ]
    public Task Fix_after_pragma_restore_places_member_and_keeps_its_suppressed_attribute_as_written()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        // The fixture's own restore re-enables ASCA0001 under a prepended blanket disable, so the framework's
        // suppression pass does not apply.
        test.TestBehaviors |= TestBehaviors.SkipSuppressionCheck;

        return test.VerifyAsync(
            """
            class C
            {
            #pragma warning disable ASCA0001
                    [System.Obsolete( "x" )]
            #pragma warning restore ASCA0001
                    ↓void M() { }↑
            }
            """,
            """
            class C
            {
            #pragma warning disable ASCA0001
                    [System.Obsolete( "x" )]
            #pragma warning restore ASCA0001
                void M() { }
            }
            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Directive
        )
    ]
    public Task No_diagnostic_for_suppressed_declaration_header_after_its_attribute()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest();

        // The fixture's own restore re-enables ASCA0001 under a prepended blanket disable, so the framework's
        // suppression pass does not apply.
        test.TestBehaviors |= TestBehaviors.SkipSuppressionCheck;

        return test.VerifyAsync(
            """
            class C
            {
                [System.Obsolete]
            #pragma warning disable ASCA0001
            void M()
            #pragma warning restore ASCA0001
                {
                    int x = 1;
                }
            }
            """
        );
    }


    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(LocalDeclarationStatementSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Directive
        )
    ]
    public Task Fix_after_indented_pragma_restore_spaces_the_first_statement()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        // The fixture's own restore re-enables ASCA0001 under a prepended blanket disable, so the framework's
        // suppression pass does not apply.
        test.TestBehaviors |= TestBehaviors.SkipSuppressionCheck;

        return test.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    #pragma warning disable ASCA0001
                    int   x = 1;
                    #pragma warning restore ASCA0001
                    ↓int   y = 2↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    #pragma warning disable ASCA0001
                    int   x = 1;
                    #pragma warning restore ASCA0001
                    int y = 2;
                }
            }
            """
        );
    }


    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Directive,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_after_pragma_restore_below_blank_line_indents_the_first_statement()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        // The fixture's own restore re-enables ASCA0001 under a prepended blanket disable, so the framework's
        // suppression pass does not apply.
        test.TestBehaviors |= TestBehaviors.SkipSuppressionCheck;

        return test.VerifyAsync(
            """
            class C
            {
                void M()
                ↓{
            #pragma warning disable ASCA0001
                    int   x = 1;

            #pragma warning restore ASCA0001
            int y = 2;
                }↑
            }
            """,
            """
            class C
            {
                void M()
                {
            #pragma warning disable ASCA0001
                    int   x = 1;

            #pragma warning restore ASCA0001
                    int y = 2;
                }
            }
            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Directive,
            Gaps = Gap.WhitespaceOnlyLines
        )
    ]
    public Task Fix_whitespace_only_line_after_pragma_restore_becomes_empty()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        // The fixture's own restore re-enables ASCA0001 under a prepended blanket disable, so the framework's
        // suppression pass does not apply.
        test.TestBehaviors |= TestBehaviors.SkipSuppressionCheck;

#pragma warning disable ASCA0001
        return test.VerifyAsync(
            "class C\n" +
            "{\n" +
            "    void M()\n" +
            "    ↓{\n" +
            "#pragma warning disable ASCA0001\n" +
            "        int a=1;\n" +
            "#pragma warning restore ASCA0001\n" +
            "   \n" +
            "        // after\n" +
            "        int b=2;\n" +
            "    }↑\n" +
            "}\n",
            "class C\n" +
            "{\n" +
            "    void M()\n" +
            "    {\n" +
            "#pragma warning disable ASCA0001\n" +
            "        int a=1;\n" +
            "#pragma warning restore ASCA0001\n" +
            "\n" +
            "        // after\n" +
            "        int b = 2;\n" +
            "    }\n" +
            "}\n"
        );
#pragma warning restore ASCA0001
    }

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.LineEndingMismatch,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            EndOfLine = LineEnding.Lf,
            Trivia = TriviaKind.Directive,
            InputEndOfLine = InputLineEnding.CrLf
        )
    ]
    public Task Fix_line_endings_after_pragma_restore_take_configured_line_ending()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
                .CreateTest()
                .WithEndOfLine("lf");

        // The fixture's own restore re-enables ASCA0001 under a prepended blanket disable, so the framework's
        // suppression pass does not apply.
        test.TestBehaviors |= TestBehaviors.SkipSuppressionCheck;

#pragma warning disable ASCA0001
        return test.VerifyAsync(
            "↓class C\r\n" +
            "{\r\n" +
            "    void M()\r\n" +
            "    {\r\n" +
            "#pragma warning disable ASCA0001\r\n" +
            "        int a=1;\r\n" +
            "#pragma warning restore ASCA0001\r\n" +
            "\r\n" +
            "        // after\r\n" +
            "        int b = 2;\r\n" +
            "    }\r\n" +
            "}\r\n" +
            "↑",
            "class C\n" +
            "{\n" +
            "    void M()\n" +
            "    {\n" +
            "#pragma warning disable ASCA0001\r\n" +
            "        int a=1;\r\n" +
            "#pragma warning restore ASCA0001\r\n" +
            "\n" +
            "        // after\n" +
            "        int b = 2;\n" +
            "    }\n" +
            "}\n"
        );
#pragma warning restore ASCA0001
    }

    // Escaped: bare CR next to #pragma warning disable must not merge with the directive's LF into CRLF.
    [Test]
    [
        TestArea(
            typeof(CompilationUnitSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.LineEndingMismatch,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            EndOfLine = LineEnding.Cr,
            Trivia = TriviaKind.Directive,
            Gaps = Gap.SingleBlankLine,
            InputEndOfLine = InputLineEnding.Lf
        )
    ]
    public Task Fix_bare_cr_next_to_pragma_disable_keeps_blank_line_in_one_pass()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
                .CreateTest()
                .WithEndOfLine("cr");

        test.TestBehaviors |= TestBehaviors.SkipSuppressionCheck;

#pragma warning disable ASCA0001
        return test.VerifyAsync(
            "↓class A { }\n" +
            "\n" +
            "#pragma warning disable ASCA0001\n" +
            "class B { }\n" +
            "#pragma warning restore ASCA0001\n" +
            "↑",
            "class A { }\r" +
            "\r" +
            "#pragma warning disable ASCA0001\n" +
            "class B { }\n" +
            "#pragma warning restore ASCA0001\n"
        );
#pragma warning restore ASCA0001
    }

    // Escaped: bare CR on #pragma warning restore must not merge with the following normalized LF into CRLF.
    [Test]
    [
        TestArea(
            typeof(CompilationUnitSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.LineEndingMismatch,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            EndOfLine = LineEnding.Lf,
            Trivia = TriviaKind.Directive,
            Gaps = Gap.SingleBlankLine,
            InputEndOfLine = InputLineEnding.Cr
        )
    ]
    public Task Fix_bare_cr_after_pragma_restore_keeps_blank_line_under_lf()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
                .CreateTest()
                .WithEndOfLine("lf");

        test.TestBehaviors |= TestBehaviors.SkipSuppressionCheck;

#pragma warning disable ASCA0001
        return test.VerifyAsync(
            "#pragma warning disable ASCA0001\r" +
            "class A { }\r" +
            "#pragma warning restore ASCA0001\r" +
            "\r" +
            "↓class B { }\r" +
            "↑",
            "#pragma warning disable ASCA0001\r" +
            "class A { }\r" +
            "#pragma warning restore ASCA0001\n" +
            "\n" +
            "class B { }\n"
        );
#pragma warning restore ASCA0001
    }

    // Escaped: a whitespace-only line between CR and LF must stay a blank line rather than merging into CRLF.
    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Directive | TriviaKind.LineComment,
            Gaps = Gap.WhitespaceOnlyLines,
            InputEndOfLine = InputLineEnding.Mixed
        )
    ]
    public Task Fix_whitespace_only_line_between_cr_and_lf_after_pragma_restore_keeps_blank_line()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.TestBehaviors |= TestBehaviors.SkipSuppressionCheck;

#pragma warning disable ASCA0001
        return test.VerifyAsync(
            "class C\n" +
            "{\n" +
            "    void M()\n" +
            "    ↓{\n" +
            "#pragma warning disable ASCA0001\n" +
            "        int a = 1;\n" +
            "#pragma warning restore ASCA0001\n" +
            "        // note\r" +
            "  \n" +
            "        int b = 2;\n" +
            "    }↑\n" +
            "}\n",
            "class C\n" +
            "{\n" +
            "    void M()\n" +
            "    {\n" +
            "#pragma warning disable ASCA0001\n" +
            "        int a = 1;\n" +
            "#pragma warning restore ASCA0001\n" +
            "        // note\n" +
            "\n" +
            "        int b = 2;\n" +
            "    }\n" +
            "}\n"
        );
#pragma warning restore ASCA0001
    }

    [Test]
    [
        TestArea(
            typeof(CompilationUnitSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Directive | TriviaKind.LineComment
        )
    ]
    public Task Fix_indented_trailing_comment_after_pragma_restore()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.TestBehaviors |= TestBehaviors.SkipSuppressionCheck;

        return test.VerifyAsync(
            """
            #pragma warning disable ASCA0001
            class C { }
            #pragma warning restore ASCA0001
                // trailing comment↓↑
            """,
            """
            #pragma warning disable ASCA0001
            class C { }
            #pragma warning restore ASCA0001
            // trailing comment
            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(CompilationUnitSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Directive | TriviaKind.LineComment,
            FinalNewline = FinalNewline.Present
        )
    ]
    public Task No_diagnostic_for_suppressed_region_open_to_the_file_end()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest();

        // The fixture's own restore re-enables ASCA0001 under a prepended blanket disable, so the framework's
        // suppression pass does not apply.
        test.TestBehaviors |= TestBehaviors.SkipSuppressionCheck;

        return test.VerifyAsync(
            """
            #pragma warning disable ASCA0001
            class C { }
            #pragma warning restore ASCA0001
            #pragma warning disable ASCA0001
                // suppressed comment at EOF

            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(GlobalStatementSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.NoBlankLines
        )
    ]
    public Task Fix_top_level_using_declaration_gaps_and_grouping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                ↓System.Console.WriteLine(1);
                using System.IO.MemoryStream a = new();
                await using System.IO.MemoryStream b = new();
                using System.IO.MemoryStream c =
                    new();
                using System.IO.MemoryStream d = new();
                System.Console.WriteLine(2);↑
                """,
                """
                System.Console.WriteLine(1);

                using System.IO.MemoryStream a = new();
                await using System.IO.MemoryStream b = new();

                using System.IO.MemoryStream c =
                    new();

                using System.IO.MemoryStream d = new();

                System.Console.WriteLine(2);
                """
            );
}

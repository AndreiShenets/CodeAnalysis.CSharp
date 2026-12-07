using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.NamespaceDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(NamespaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.NoBlankLines
        )
    ]
    public Task Fix_expands_direct_sections_and_applies_common_member_spacing()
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
            ↓namespace Example { extern alias First; extern alias Second; using FirstNamespace = First::AndreiShenets.CodeAnalysis.CSharp; using SecondNamespace = Second::AndreiShenets.CodeAnalysis.CSharp; struct A { } struct B { } class C { } class D { } }↑
            """,
            """
            namespace Example
            {
                extern alias First;
                extern alias Second;

                using FirstNamespace = First::AndreiShenets.CodeAnalysis.CSharp;
                using SecondNamespace = Second::AndreiShenets.CodeAnalysis.CSharp;

                struct A { }
                struct B { }

                class C { }

                class D { }
            }
            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(NamespaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_corrects_body_boundaries_and_member_spacing_preserving_larger_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example


                    {


            using Alias =
                    System.String;
            using System;


                    [System.Flags]
                enum E { None = 0, First = 1 }


            struct A { }
            struct B
                {
                }
            struct C { }


                    }↑
            """,
            """
            namespace Example
            {
                using Alias =
                    System.String;
                using System;


                [System.Flags]
                enum E { None = 0, First = 1 }


                struct A { }

                struct B
                {
                }

                struct C { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(NamespaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_places_separated_name_and_body_preserving_name_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace // keyword comment

                    /* name comment */ Example.//Protective comment
                    Services

                    /* body comment */ { }↑
            """,
            """
            namespace // keyword comment
                /* name comment */
                Example.//Protective comment
                    Services
            /* body comment */
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(NamespaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Trivia = TriviaKind.BlockComment,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_multiline_empty_body_and_standalone_semicolon_remove_structural_gaps_without_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example {


                    }

                    /* terminator */ ;↑
            """,
            """
            namespace Example
            {
            }
            /* terminator */
            ;
            """
        );

    [Test]
    [
        TestArea(
            typeof(NamespaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Empty,
            Trivia = TriviaKind.BlockComment,
            MaxLineLength = 32
        )
    ]
    public Task No_diagnostic_for_overlong_empty_and_comment_only_bodies_or_inline_optional_semicolon() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                namespace Example.Application.Services.CustomerManagement { };
                namespace CommentOnly { /* a long comment does not select a width action */ }
                """
            );

    [Test]
    [
        TestArea(
            typeof(NamespaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_empty_body_comments_use_entry_baseline_and_keep_opener_attachment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example { // opener

                    // interior

                    }↑
            """,
            """
            namespace Example
            { // opener
                // interior
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(NamespaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task Fix_multiline_header_comment_moves_name_and_body_without_shifting_comment_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace /* header
              exact interior */ Example { }↑
            """,
            """
            namespace /* header
              exact interior */
                Example
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(NamespaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task No_diagnostic_for_exterior_multiline_comment_after_compact_body() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            namespace Example { } /* exterior
              exact interior */
            """
        );

    [Test]
    [
        TestArea(
            typeof(NamespaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_missing_whitespace_at_header_braces_and_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace@N{};↑
            """,
            """
            namespace @N { };
            """
        );

    [Test]
    [
        TestArea(
            typeof(NamespaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_excess_whitespace_at_header_braces_and_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace	  @N  {  }  ;↑
            """,
            """
            namespace @N { };
            """
        );
}

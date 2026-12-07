using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FileScopedNamespaceDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(FileScopedNamespaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.NoBlankLines
        )
    ]
    public Task Fix_places_all_direct_sections_at_namespace_baseline()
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
            ↓namespace Example; extern alias First; extern alias Second; using FirstNamespace =
                First::AndreiShenets.CodeAnalysis.CSharp; using SecondNamespace = Second::AndreiShenets.CodeAnalysis.CSharp; struct A { } struct B { } struct C
            {
            } struct D { } class E { } class F { }↑
            """,
            """
            namespace Example;

            extern alias First;
            extern alias Second;

            using FirstNamespace =
                First::AndreiShenets.CodeAnalysis.CSharp;
            using SecondNamespace = Second::AndreiShenets.CodeAnalysis.CSharp;

            struct A { }
            struct B { }

            struct C
            {
            }

            struct D { }

            class E { }

            class F { }
            """
        );
    }

    [Test]
    [
        TestArea(
            typeof(FileScopedNamespaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_corrects_entry_indentation_preserving_larger_header_and_section_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example;


                using System;


                    [System.Flags]
            enum E { None = 0, First = 1 }


                    class C { }↑
            """,
            """
            namespace Example;


            using System;


            [System.Flags]
            enum E { None = 0, First = 1 }


            class C { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(FileScopedNamespaceDeclarationSyntax),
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
    public Task Fix_places_separated_name_and_semicolon_preserving_name_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace // keyword comment

                    /* name comment */ Example.//Protective comment
                    Services

                    /* terminator comment */ ;↑
            """,
            """
            namespace // keyword comment
                /* name comment */
                Example.//Protective comment
                    Services
            /* terminator comment */
            ;
            """
        );

    [Test]
    [
        TestArea(
            typeof(FileScopedNamespaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Empty,
            MaxLineLength = 32,
            FinalNewline = FinalNewline.Absent
        )
    ]
    public Task No_diagnostic_for_overlong_empty_namespace_has_no_trailing_gap() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                namespace Example.Application.Services.CustomerManagement;
                """
            );

    [Test]
    [
        TestArea(
            typeof(FileScopedNamespaceDeclarationSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_at_keyword_name_and_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace  	 Example  ;↑
            """,
            """
            namespace Example;
            """
        );
}

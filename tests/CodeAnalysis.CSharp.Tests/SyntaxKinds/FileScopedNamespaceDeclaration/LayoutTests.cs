using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.FileScopedNamespaceDeclaration;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(FileScopedNamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.NoBlankLines
    )]
    public Task Fix_places_all_direct_sections_at_namespace_baseline()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.TestState.AdditionalReferences.Add(
            MetadataReference.CreateFromFile(
                typeof(StructuralHonestyAnalyzer).Assembly.Location,
                MetadataReferenceProperties.Assembly.WithAliases(["First", "Second"])
            )
        );

        return test.VerifyAsync(
            """
            ↓namespace Example; extern alias First; extern alias Second; using FirstNamespace = First::AndreiShenets.CodeAnalysis.CSharp; using SecondNamespace = Second::AndreiShenets.CodeAnalysis.CSharp; struct A { } struct B { } class C { } class D { }↑
            """,
            """
            namespace Example;

            extern alias First;
            extern alias Second;

            using FirstNamespace = First::AndreiShenets.CodeAnalysis.CSharp;
            using SecondNamespace = Second::AndreiShenets.CodeAnalysis.CSharp;

            struct A { }
            struct B { }

            class C { }

            class D { }
            """
        );
    }

    [Test]
    [TestArea(
        typeof(FileScopedNamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_corrects_entry_indentation_preserving_larger_header_and_section_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example;


                using System;


                struct A { }


                struct B { }↑
            """,
            """
            namespace Example;


            using System;


            struct A { }


            struct B { }
            """
        );

    [Test]
    [TestArea(
        typeof(FileScopedNamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.Documentation | TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_separates_multiline_members_outside_comment_groups_but_not_multiline_usings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example;

            using Alias =
                System.String;
            using System;
            struct A { } // first member
            /// <summary>Multiline member.</summary>
            struct B
            {
            }
            // first comment for C

            // second comment for C
            struct C { }↑
            """,
            """
            namespace Example;

            using Alias =
                System.String;
            using System;

            struct A { } // first member

            /// <summary>Multiline member.</summary>
            struct B
            {
            }

            // first comment for C

            // second comment for C
            struct C { }
            """
        );

    [Test]
    [TestArea(
        typeof(QualifiedNameSyntax),
        typeof(FileScopedNamespaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_places_name_and_standalone_semicolon_without_rewriting_name_interior_or_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace

                    Example.

                         Services

                    ;↑
            """,
            """
            namespace
                Example.

                         Services
            ;
            """
        );

    [Test]
    [TestArea(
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
    )]
    public Task No_diagnostic_for_overlong_empty_namespace_preserves_inline_spacing_without_trailing_gap() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                namespace   Example.Application.Services.CustomerManagement   ;
                """
            );

    [Test]
    [TestArea(
        typeof(EnumDeclarationSyntax),
        typeof(FileScopedNamespaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Gaps = Gap.NoBlankLines
    )]
    public Task Fix_places_attributed_member_start_without_shifting_delegated_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example;
                    [System.Flags]
            enum E {
              None = 0, First = 1
                     }↑
            """,
            """
            namespace Example;

            [System.Flags]
            enum E {
              None = 0, First = 1
                     }
            """
        );

    [Test]
    [TestArea(
        typeof(FileScopedNamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Gaps = Gap.NoBlankLines
    )]
    public Task Fix_composes_with_supported_children_at_unindented_namespace_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example;
                    class C
            {
                void M() { return; }
            }↑
            """,
            """
            namespace Example;

            class C
            {
                void M()
                {
                    return;
                }
            }
            """
        );
}

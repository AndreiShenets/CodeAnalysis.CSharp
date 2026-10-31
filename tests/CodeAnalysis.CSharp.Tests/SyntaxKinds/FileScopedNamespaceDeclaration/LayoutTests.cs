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
        typeof(UsingDirectiveSyntax),
        typeof(FileScopedNamespaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Gaps = Gap.NoBlankLines
    )]
    public Task Fix_requires_blank_line_before_first_import() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example;
            using System;↑
            """,
            """
            namespace Example;

            using System;
            """
        );

    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
        typeof(FileScopedNamespaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Gaps = Gap.NoBlankLines
    )]
    public Task Fix_requires_blank_line_before_first_member_without_imports() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example;
            struct S { }↑
            """,
            """
            namespace Example;

            struct S { }
            """
        );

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
    public Task Fix_corrects_entry_indentation_preserving_larger_gaps_and_file_end() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example;


                using System;


                struct A { }


                struct B { }


            ↑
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
        Gaps = Gap.NoBlankLines
    )]
    public Task Fix_separates_multiline_members_but_not_multiline_using_directives() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example;

            using Alias =
                System.String;
            using System;
            struct A { }
            struct B
            {
            }
            struct C { }
            class D { }
            struct E { }↑
            """,
            """
            namespace Example;

            using Alias =
                System.String;
            using System;

            struct A { }

            struct B
            {
            }

            struct C { }

            class D { }

            struct E { }
            """
        );

    [Test]
    [TestArea(
        typeof(FileScopedNamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task No_diagnostic_for_grouped_imports_and_common_member_spacing() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            namespace Example;

            using System;
            using System.Collections.Generic;

            struct A { }
            struct B { }

            class C { }

            struct D { }
            """
        );

    [Test]
    [TestArea(
        typeof(FileScopedNamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_header_continuation_and_standalone_semicolon_without_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace

                    Example.Services

                    ;↑
            """,
            """
            namespace
                Example.Services
            ;
            """
        );

    [Test]
    [TestArea(
        typeof(FileScopedNamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Gaps = Gap.NoBlankLines
    )]
    public Task No_diagnostic_for_authored_name_and_semicolon_separation() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            namespace
                Example.Services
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
        MaxLineLength = 32
    )]
    public Task No_diagnostic_for_overlong_header_or_authored_inline_spacing() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                namespace   Example.Application.Services.CustomerManagement   ;
                """
            );

    [Test]
    [TestArea(
        typeof(FileScopedNamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Gaps = Gap.NoBlankLines,
        FinalNewline = FinalNewline.Absent
    )]
    public Task No_diagnostic_for_empty_namespace_without_trailing_gap() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            namespace Example;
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
    public Task Fix_places_name_start_without_rewriting_qualified_name_interior() =>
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

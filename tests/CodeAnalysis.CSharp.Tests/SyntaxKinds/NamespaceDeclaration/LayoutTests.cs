using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.NamespaceDeclaration;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(NamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.NoBlankLines
    )]
    public Task Fix_expands_direct_sections_and_applies_common_member_spacing()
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
    [TestArea(
        typeof(UsingDirectiveSyntax),
        typeof(NamespaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_expands_import_only_body_without_container_edge_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example { using System; }↑
            """,
            """
            namespace Example
            {
                using System;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
        typeof(NamespaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_expands_member_only_body_without_missing_section_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example { struct S { } }↑
            """,
            """
            namespace Example
            {
                struct S { }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(NamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_removes_brace_edge_gaps_but_preserves_internal_grouping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example


                    {


            using System;


            struct A { }


            struct B { }


                    }↑
            """,
            """
            namespace Example
            {
                using System;


                struct A { }


                struct B { }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(NamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.NoBlankLines
    )]
    public Task Fix_separates_multiline_members_but_preserves_using_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example
            {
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
            }↑
            """,
            """
            namespace Example
            {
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
            }
            """
        );

    [Test]
    [TestArea(
        typeof(NamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task No_diagnostic_for_grouped_imports_and_members() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            namespace Example
            {
                using System;
                using System.Collections.Generic;

                struct A { }
                struct B { }

                class C { }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(NamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_continued_name_moves_compact_empty_body_below_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace

                    Example.Services { }↑
            """,
            """
            namespace
                Example.Services
            { }
            """
        );

    [Test]
    [TestArea(
        typeof(QualifiedNameSyntax),
        typeof(NamespaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_multiline_name_moves_body_without_rewriting_name_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example.

                     Services { }↑
            """,
            """
            namespace Example.

                     Services
            { }
            """
        );

    [Test]
    [TestArea(
        typeof(NamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_authored_multiline_empty_body_stays_multiline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example {


                    }↑
            """,
            """
            namespace Example
            {
            }
            """
        );

    [Test]
    [TestArea(
        typeof(NamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Gaps = Gap.NoBlankLines
    )]
    public Task No_diagnostic_for_authored_body_separation_and_continued_name() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            namespace
                Example.Services
            { }
            """
        );

    [Test]
    [TestArea(
        typeof(NamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        Items = ItemCount.Empty,
        MaxLineLength = 32
    )]
    public Task No_diagnostic_for_overlong_compact_empty_body_or_inline_spacing() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                namespace   Example.Application.Services.CustomerManagement   { }
                """
            );

    [Test]
    [TestArea(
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
    )]
    public Task No_diagnostic_for_overlong_compact_comment_only_body() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                namespace Example { /* a long comment does not select a width action */ }
                """
            );

    [Test]
    [TestArea(
        typeof(NamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_standalone_optional_semicolon_preserves_authored_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example
            {
            }

                    ;↑
            """,
            """
            namespace Example
            {
            }
            ;
            """
        );

    [Test]
    [TestArea(
        typeof(NamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty
    )]
    public Task No_diagnostic_for_inline_optional_semicolon() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            namespace Example { } ;
            """
        );

    [Test]
    [TestArea(
        typeof(EnumDeclarationSyntax),
        typeof(NamespaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_places_attributed_entry_and_composes_header_placement_preserving_enum_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example
            {
                    [System.Flags]
            enum E {
              None = 0, First = 1
                     }
            }↑
            """,
            """
            namespace Example
            {
                [System.Flags]
                enum E {
              None = 0, First = 1
                     }
            }
            """
        );
}

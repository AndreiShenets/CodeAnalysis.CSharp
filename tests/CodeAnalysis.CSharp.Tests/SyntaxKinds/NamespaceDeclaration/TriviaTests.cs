using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.NamespaceDeclaration;

public class TriviaTests
{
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
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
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
    [TestArea(
        typeof(StructDeclarationSyntax),
        typeof(NamespaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_body_edge_comments_follow_interior_baseline_including_before_closer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example
            {

            // member comment
            struct S { } // member trailing

            // final interior comment

            }↑
            """,
            """
            namespace Example
            {
                // member comment
                struct S { } // member trailing
                // final interior comment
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
        Trivia = TriviaKind.LineComment | TriviaKind.BlockComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_guarding_header_and_semicolon_comments_use_their_owned_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace // keyword

                    /* name */ Example

                    /* body */ { }

                    /* terminator */ ;↑
            """,
            """
            namespace // keyword
                /* name */
                Example
            /* body */
            { }
            /* terminator */
            ;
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
        Trivia = TriviaKind.MultilineComment
    )]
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
    [TestArea(
        typeof(NamespaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task No_diagnostic_for_exterior_multiline_comment_after_compact_body() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            namespace Example { } /* exterior
              exact interior */
            """
        );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(NamespaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.Documentation | TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_member_gaps_stay_outside_documentation_and_comment_groups() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example
            {
                class A { } // first class
                /// <summary>Second class.</summary>
                class B { }
                // first struct comment

                // second struct comment
                struct S { }
            }↑
            """,
            """
            namespace Example
            {
                class A { } // first class

                /// <summary>Second class.</summary>
                class B { }

                // first struct comment

                // second struct comment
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
        Trivia = TriviaKind.Directive | TriviaKind.DisabledText,
        Gaps = Gap.NoBlankLines,
        Branch = ConditionalBranch.First
    )]
    public Task Fix_section_gaps_around_directives_preserve_disabled_branch() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example
            {
            #if true
                using System;
            #else
                untouched disabled text

            #endif
                struct S { }
            }↑
            """,
            """
            namespace Example
            {
            #if true
                using System;

            #else
                untouched disabled text

            #endif

                struct S { }
            }
            """
        );
}

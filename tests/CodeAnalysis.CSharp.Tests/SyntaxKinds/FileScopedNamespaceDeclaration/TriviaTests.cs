using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.FileScopedNamespaceDeclaration;

public class TriviaTests
{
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
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_header_gap_follows_trailing_comment_and_precedes_leading_comment_group() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example; // namespace comment
            // first import comment

            // second import comment
            using System;↑
            """,
            """
            namespace Example; // namespace comment

            // first import comment

            // second import comment
            using System;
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
        Trivia = TriviaKind.LineComment | TriviaKind.BlockComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_guarding_comments_use_name_continuation_and_semicolon_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace // keyword comment

                    /* name comment */ Example

                    /* terminator comment */ ;↑
            """,
            """
            namespace // keyword comment
                /* name comment */
                Example
            /* terminator comment */
            ;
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
        Items = ItemCount.Empty,
        Trivia = TriviaKind.MultilineComment,
        Gaps = Gap.NoBlankLines
    )]
    public Task Fix_places_name_below_trailing_multiline_comment_without_shifting_comment_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace /* header
              exact interior */ Example;↑
            """,
            """
            namespace /* header
              exact interior */
                Example;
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
        Trivia = TriviaKind.LineComment | TriviaKind.BlockComment,
        Gaps = Gap.NoBlankLines
    )]
    public Task No_diagnostic_for_guarded_name_and_standalone_semicolon() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            namespace /* keyword comment */
                Example // name comment
            // terminator comment
            ;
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
        Trivia = TriviaKind.Directive | TriviaKind.DisabledText,
        Gaps = Gap.NoBlankLines,
        Branch = ConditionalBranch.First
    )]
    public Task Fix_header_and_section_gaps_around_directives_preserve_disabled_branch() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example;
            #if true
            using System;
            #else
                untouched disabled text

            #endif
            struct S { }↑
            """,
            """
            namespace Example;

            #if true

            using System;

            #else
                untouched disabled text

            #endif

            struct S { }
            """
        );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(FileScopedNamespaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.Documentation | TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_member_gaps_remain_outside_documentation_and_comment_groups() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            ↓namespace Example;

            class A { } // first class
            /// <summary>Second class.</summary>
            class B { }
            // first comment for the struct

            // second comment for the struct
            struct S { }↑
            """,
            """
            namespace Example;

            class A { } // first class

            /// <summary>Second class.</summary>
            class B { }

            // first comment for the struct

            // second comment for the struct
            struct S { }
            """
        );
}

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.DelegateDeclaration;

public class TriviaTests
{
    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_comment_guarded_parameter_opener_uses_flat_header_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void
                    D<T> // parameters

                  (T value) where T : class;↑
                """,
                """
                delegate void
                    D<T> // parameters
                    (T value)
                        where T : class;
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Trivia = TriviaKind.BlockComment
    )]
    public Task No_diagnostic_for_block_comment_protecting_detached_parameters() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            delegate void D /* keep separation */
                ();
            """
        );

    [Test]
    [TestArea(
        typeof(DelegateDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_header_comments_follow_components_and_terminator_comments_use_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate /* keyword
                 exact */ void

                  /* name
                   detail */ D<T>()
                where T : class

                      /* terminator
                       detail */ ;↑
                """,
                """
                delegate /* keyword
                 exact */
                    void
                    /* name
                     detail */
                    D<T>()
                        where T : class
                /* terminator
                 detail */
                ;
                """
            );

    [Test]
    [TestArea(
        typeof(DelegateDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task Fix_semicolon_after_trailing_multiline_comment_separates_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete] delegate void D() /* trailing
                  exact */ ;↑
                """,
                """
                [System.Obsolete]
                delegate void D() /* trailing
                  exact */
                ;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment | TriviaKind.BlockComment | TriviaKind.MultilineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_section_boundary_comments_preserve_attachment_and_remove_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓delegate void D<T, U>() // header

                // first

                where T : class /* trailing
                 exact */

                /* second */ where U : class;↑
                """,
                """
                delegate void D<T, U>() // header
                    // first
                    where T : class /* trailing
                 exact */
                    /* second */
                    where U : class;
                """
            );

    [Test]
    [TestArea(
        typeof(DelegateDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Directive | TriviaKind.DisabledText,
        Gaps = Gap.SingleBlankLine,
        Branch = ConditionalBranch.First
    )]
    public Task Fix_directive_guarded_opener_and_semicolon_preserve_disabled_branch() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                ↓delegate void D<T>

                 #if FIRST

                  (T value)
                 #else
                   (T other /* untouched */)

                 #endif

                where T : class
                 #region Terminator

                     ;
                 #endregion↑
                """,
                """
                delegate void D<T>
                 #if FIRST
                    (T value)
                 #else
                   (T other /* untouched */)

                 #endif
                    where T : class
                 #region Terminator
                ;
                 #endregion
                """
            );

    [Test]
    [TestArea(
        typeof(DelegateDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Directive | TriviaKind.DisabledText,
        Gaps = Gap.SingleBlankLine,
        Branch = ConditionalBranch.Alternative
    )]
    public Task Fix_alternative_directive_branch_preserves_disabled_parameter_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓delegate void D<T>

                 #if FIRST

                  (T value)
                 #else
                   (T other /* untouched */)

                 #endif

                where T : class
                 #region Terminator

                     ;
                 #endregion↑
                """,
                """
                delegate void D<T>
                 #if FIRST

                  (T value)
                 #else
                    (T other /* untouched */)
                 #endif
                    where T : class
                 #region Terminator
                ;
                 #endregion
                """
            );

    [Test]
    [TestArea(
        typeof(DelegateDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Documentation | TriviaKind.MultilineComment | TriviaKind.BlockComment
    )]
    public Task No_diagnostic_for_exterior_documentation_and_trailing_comment_breaks() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            /// <summary>
            /// Exact documentation.
            /// </summary>
            [System.Obsolete] delegate void D() /* inline */ ; /* exterior
              exact */
            """
        );
}

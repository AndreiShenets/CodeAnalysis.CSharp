using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InterfaceDeclaration;

public class TriviaTests
{
    [Test]
    [TestArea(
        typeof(InterfaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_structural_gaps_at_header_base_constraint_and_body_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓public

                interface I<T, U>


                  : System.IDisposable

                where T : class


                where U : class


                  { }↑
                """,
                """
                public
                    interface I<T, U>
                    : System.IDisposable
                        where T : class
                        where U : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(InterfaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Trivia = TriviaKind.LineComment | TriviaKind.MultilineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_comment_only_body_uses_member_baseline_for_comments_and_declaration_baseline_for_closer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I { // opener

                /* body
                  exact */

                  }↑
                """,
                """
                interface I
                { // opener
                    /* body
                      exact */
                }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment | TriviaKind.BlockComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_section_comments_stay_with_preceding_tokens_or_following_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I<T, U> // header

                // first clause
                where T : class /* trailing */

                // second clause
                where U : class
                { }↑
                """,
                """
                interface I<T, U> // header
                    // first clause
                    where T : class /* trailing */
                    // second clause
                    where U : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(InterfaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.BlockComment
    )]
    public Task No_diagnostic_for_inline_comments_at_owned_header_boundaries() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I<T, U> /* header */ where T : class /* sibling */ where U : class /* body */ { }
            """
        );

    [Test]
    [TestArea(
        typeof(InterfaceDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Documentation | TriviaKind.MultilineComment | TriviaKind.LineComment,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_final_clause_body_boundary_preserves_documentation_and_comment_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                /// <summary>Exact documentation.</summary>
                ↓[System.Obsolete]
                interface I<T>
                where T : class /* trailing
                 exact */


                  // body

                  { }↑
                """,
                """
                /// <summary>Exact documentation.</summary>
                [System.Obsolete]
                interface I<T>
                    where T : class /* trailing
                 exact */
                // body
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.Directive | TriviaKind.DisabledText,
        Gaps = Gap.SingleBlankLine,
        Branch = ConditionalBranch.First
    )]
    public Task Fix_directive_boundaries_preserve_disabled_branch_and_directive_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                ↓interface I<T, U>
                 #if FIRST

                where T : class

                 #else
                  where T : struct /* alternate */

                 #endif

                  #pragma warning disable CS0618

                where U : class
                { }↑
                """,
                """
                interface I<T, U>
                 #if FIRST
                    where T : class
                 #else
                  where T : struct /* alternate */

                 #endif
                  #pragma warning disable CS0618
                    where U : class
                { }
                """
            );
}

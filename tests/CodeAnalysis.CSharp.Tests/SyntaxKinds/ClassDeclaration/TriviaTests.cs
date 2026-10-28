using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.ClassDeclaration;

public class TriviaTests
{
    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_structural_gaps_at_both_section_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>


                where T : class


                where U : class
                { }↑
                """,
                """
                class C<T, U>
                    where T : class
                    where U : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_trailing_comments_stay_with_header_and_preceding_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>  // header

                where T : class  // first clause

                where U : class
                { }↑
                """,
                """
                class C<T, U>  // header
                    where T : class  // first clause
                    where U : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task Fix_sibling_comment_uses_section_baseline_after_constraint_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C<T, U>
                    where T
                        : class,
                        new()
                /* sibling
                  explanation */ where U : class,
                new()
                { }↑
                """,
                """
                class C<T, U>
                    where T
                        : class,
                        new()
                    /* sibling
                      explanation */
                    where U
                        : class,
                        new()
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Directive | TriviaKind.DisabledText | TriviaKind.BlockComment,
        Branch = ConditionalBranch.First
    )]
    public Task Fix_conditional_section_with_symbol_preserves_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("REFERENCE")
            .VerifyAsync(
                """
                ↓class C<T, U>
                 #if REFERENCE

                 where T : class /* reference */

                #else
                  where T : struct  /* value */

                #endif
                where U : class
                { }↑
                """,
                """
                class C<T, U>
                 #if REFERENCE
                    where T : class /* reference */
                #else
                  where T : struct  /* value */

                #endif
                    where U : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Directive | TriviaKind.DisabledText | TriviaKind.BlockComment,
        Branch = ConditionalBranch.Alternative
    )]
    public Task Fix_conditional_section_without_symbol_preserves_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols()
            .VerifyAsync(
                """
                ↓class C<T, U>
                 #if REFERENCE

                 where T : class /* reference */

                #else
                  where T : struct  /* value */

                #endif
                where U : class
                { }↑
                """,
                """
                class C<T, U>
                 #if REFERENCE

                 where T : class /* reference */

                #else
                    where T : struct  /* value */
                #endif
                    where U : class
                { }
                """
            );
}

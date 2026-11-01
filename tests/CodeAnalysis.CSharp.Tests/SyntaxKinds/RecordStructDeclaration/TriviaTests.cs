using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.RecordStructDeclaration;

public class TriviaTests
{
    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax), typeof(RecordDeclarationSyntax),
        AssertionKind.Fix, Trigger.Multiline, Layout.Multiline, ExpectedAction.Normalize,
        WidthPosition.NotRelevant, Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment | TriviaKind.MultilineComment,
        Gaps = Gap.MultipleBlankLines, ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_section_gaps_and_guarding_comments_keep_sibling_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T, U, V> // header


                where T : class, new() where U : class, new()

                /* sibling
                  explanation */ where V : class;↑
                """,
                """
                record struct R<T, U, V> // header
                    where T : class, new()
                    where U : class, new()
                    /* sibling
                      explanation */
                    where V : class;
                """
            );

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax), typeof(CompilationUnitSyntax),
        AssertionKind.Fix, Trigger.Multiline, Layout.Multiline, ExpectedAction.Normalize,
        WidthPosition.NotRelevant, Items = ItemCount.Empty,
        Trivia = TriviaKind.LineComment | TriviaKind.MultilineComment | TriviaKind.Documentation,
        Gaps = Gap.MultipleBlankLines, ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_comment_only_body_and_guarded_standalone_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                /// <summary>Exact record documentation.</summary>
                ↓record struct R(int Value)


                  { // opener

                /* body
                  detail */

                  }

                  // terminator
                  ;↑
                """,
                """
                /// <summary>Exact record documentation.</summary>
                record struct R(int Value)
                { // opener
                    /* body
                      detail */
                }
                // terminator
                ;
                """
            );

    [Test]
    [TestArea(
        typeof(MemberDeclarationSyntax), typeof(RecordDeclarationSyntax),
        AssertionKind.Fix, Trigger.Multiline, Layout.Multiline, ExpectedAction.Normalize,
        WidthPosition.NotRelevant, Items = ItemCount.Multiple,
        Trivia = TriviaKind.Directive | TriviaKind.DisabledText | TriviaKind.LineComment,
        Branch = ConditionalBranch.First, ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_member_gaps_outside_directives_preserve_disabled_branch() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                ↓record struct R
                {
                int First;
                #if FIRST
                // method
                void M()
                    { }
                #else
                  void M() { /* disabled exact */ }
                #endif
                int Last;
                }↑
                """,
                """
                record struct R
                {
                    int First;

                #if FIRST

                    // method
                    void M()
                    { }

                #else
                  void M() { /* disabled exact */ }
                #endif

                    int Last;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax), typeof(CompilationUnitSyntax),
        AssertionKind.Fix, Trigger.Multiline, Layout.Multiline, ExpectedAction.Normalize,
        WidthPosition.NotRelevant, Trivia = TriviaKind.LineComment,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_body_and_semicolon_boundaries_after_final_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R<T>
                where T : class // final clause

                  // body guard

                  { }

                  ;↑
                """,
                """
                record struct R<T>
                    where T : class // final clause
                // body guard
                { }
                ;
                """
            );
}

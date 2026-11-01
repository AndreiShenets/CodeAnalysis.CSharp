using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.StructDeclaration;

public class TriviaTests
{
    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task Fix_sibling_starts_and_guarding_comment_use_section_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S<T, U, V>
                    where T : class, new() where U : class, new()
                /* sibling
                  explanation */ where V : class
                { }↑
                """,
                """
                struct S<T, U, V>
                    where T : class, new()
                    where U : class, new()
                    /* sibling
                      explanation */
                    where V : class
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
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
    public Task Fix_comment_only_body_places_closer_at_declaration_and_comments_at_member_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S { // opener

                /* body
                  exact */

                  }↑
                """,
                """
                struct S
                { // opener
                    /* body
                      exact */
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MemberDeclarationSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.Documentation | TriviaKind.LineComment,
        Gaps = Gap.NoBlankLines
    )]
    public Task Fix_required_member_gap_precedes_documentation_and_preserves_larger_authored_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S
                {
                    void M()
                    { } // trailing
                    /// <summary>Exact documentation.</summary>
                    [System.Obsolete] int field;


                    int other;
                }↑
                """,
                """
                struct S
                {
                    void M()
                    { } // trailing

                    /// <summary>Exact documentation.</summary>
                    [System.Obsolete] int field;


                    int other;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(StructDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.Directive | TriviaKind.DisabledText,
        Branch = ConditionalBranch.Alternative
    )]
    public Task Fix_member_boundary_preserves_directives_and_disabled_branch() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓struct S
                {
                #if FIRST
                  int disabled;
                #else
                int active;
                #endif
                  }↑
                """,
                """
                struct S
                {
                #if FIRST
                  int disabled;
                #else
                    int active;
                #endif
                }
                """
            );
}

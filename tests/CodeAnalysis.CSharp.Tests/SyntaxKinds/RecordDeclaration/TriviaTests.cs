using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.RecordDeclaration;

public class TriviaTests
{
    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(RecordDeclarationSyntax),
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
                ↓record C<T, U, V>
                    where T : class, new() where U : class, new()
                /* sibling
                  explanation */ where V : class
                { }↑
                """,
                """
                record C<T, U, V>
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
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_comment_only_body_keeps_opener_comment_and_indents_closing_comment_inside() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record class C { // opener

                // before closer
                    }↑
                """,
                """
                record class C
                { // opener
                    // before closer
                }
                """
            );

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.BlockComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_guarded_positional_semicolon_uses_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record C(int Value)

                    /* terminator */ ;↑
                """,
                """
                record C(int Value)
                /* terminator */
                ;
                """
            );

    [Test]
    [TestArea(
        typeof(TypeParameterConstraintClauseSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.Directive | TriviaKind.DisabledText,
        Gaps = Gap.SingleBlankLine,
        Branch = ConditionalBranch.Alternative
    )]
    public Task Fix_section_directives_preserve_disabled_text_and_terminator_form() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record C<T, U>

                #if SPECIAL
                    where T :   class

                #else

                where T : class
                #endif

                #region Next

                where U : class

                #endregion
                    ;↑
                """,
                """
                record C<T, U>
                #if SPECIAL
                    where T :   class

                #else
                    where T : class
                #endif
                #region Next
                    where U : class
                #endregion
                ;
                """
            );

    [Test]
    [TestArea(
        typeof(MemberDeclarationSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.Documentation | TriviaKind.LineComment,
        Gaps = Gap.NoBlankLines
    )]
    public Task Fix_required_member_gap_precedes_documentation_and_leading_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record C
                {
                    void M()
                    { } // trailing
                    // property
                    /// <summary>Preserved documentation.</summary>
                    int P => 1;
                }↑
                """,
                """
                record C
                {
                    void M()
                    { } // trailing

                    // property
                    /// <summary>Preserved documentation.</summary>
                    int P => 1;
                }
                """
            );
}

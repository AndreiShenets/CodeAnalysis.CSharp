using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.EnumDeclaration;

public class TriviaTests
{
    [Test]
    [TestArea(
        typeof(EnumMemberDeclarationSyntax),
        typeof(EnumDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine,
        Trivia = TriviaKind.LineComment | TriviaKind.Documentation
    )]
    public Task Fix_guarded_comma_and_entry_comments_preserve_order_and_remove_list_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓enum E
                { // opener

                A // value

                // comma
                ,

                /// <summary>Second value.</summary>
                B, // trailing

                // closer
                }↑
                """,
                """
                enum E
                { // opener
                    A // value
                    // comma
                    ,
                    /// <summary>Second value.</summary>
                    B, // trailing
                    // closer
                }
                """
            );

    [Test]
    [TestArea(
        typeof(EnumMemberDeclarationSyntax),
        typeof(EnumDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine,
        Trivia = TriviaKind.Directive | TriviaKind.DisabledText
    )]
    public Task Fix_active_member_boundaries_preserve_directives_and_disabled_branch() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓enum E
                {

                #if true

                A,

                #else
                  Disabled = 99,
                #endif

                B

                }↑
                """,
                """
                enum E
                {
                #if true
                    A,
                #else
                  Disabled = 99,
                #endif
                    B
                }
                """
            );

    [Test]
    [TestArea(
        typeof(EnumDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Gaps = Gap.SingleBlankLine,
        Trivia = TriviaKind.LineComment | TriviaKind.MultilineComment
    )]
    public Task Fix_comment_only_body_uses_entry_baseline_and_keeps_comment_contents() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓enum E { // opener

                /* body
                  exact */

                    }↑
                """,
                """
                enum E
                { // opener
                    /* body
                      exact */
                }
                """
            );
}

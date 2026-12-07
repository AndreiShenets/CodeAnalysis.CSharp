using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Block;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            Items = ItemCount.Empty,
            MaxLineLength = 34,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task No_diagnostic_for_compact_comment_body_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                class C
                {
                    C()
                    { /* 12345678901234567890 */ }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Empty,
            MaxLineLength = 33,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task Fix_compact_comment_body_one_above_limit_breaks_only_closer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(33)
            .VerifyAsync(
                """
                class C
                {
                    C()
                    ↓{ /* 12345678901234567890 */ }↑
                }
                """,
                """
                class C
                {
                    C()
                    { /* 12345678901234567890 */
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Empty,
            MaxLineLength = 25,
            Trivia = TriviaKind.BlockComment | TriviaKind.LineComment
        )
    ]
    public Task Fix_unavoidable_comment_width_preserves_comment_sequence_and_suffix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    C()
                    ↓{  /* 123456789012345678901234567890 */  /* second */ }↑ // suffix
                }
                """,
                """
                class C
                {
                    C()
                    {  /* 123456789012345678901234567890 */  /* second */
                    } // suffix
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Empty,
            MaxLineLength = 25,
            Trivia =
                TriviaKind.BlockComment
                | TriviaKind.MultilineComment
        )
    ]
    public Task Fix_compact_comment_width_includes_closer_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    C()
                    ↓{ /* short */ }↑ /* suffix
                 exact */
                }
                """,
                """
                class C
                {
                    C()
                    { /* short */
                    } /* suffix
                 exact */
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Empty,
            MaxLineLength = 20,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task No_diagnostic_for_comment_free_empty_body_with_overlong_exterior_comment() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    C()
                    { } /* exterior 12345678901234567890
                 unchanged */
                }
                """
            );
}

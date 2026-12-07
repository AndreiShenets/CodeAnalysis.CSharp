using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.EqualsValueClause;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(EqualsValueClauseSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 27
        )
    ]
    public Task No_diagnostic_for_full_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                class C
                {
                    int LongMemberName = 1;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(EqualsValueClauseSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 26
        )
    ]
    public Task Fix_splits_after_trailing_equals_when_line_exceeds_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                class C
                {
                    int LongMemberName ↓= 1↑;
                }
                """,
                """
                class C
                {
                    int LongMemberName =
                        1;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(EqualsValueClauseSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 30,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_for_unavoidable_width_after_leading_or_separated_value() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    string Leading
                        = "A string longer than the configured limit";

                    string Separated =
                        "A string longer than the configured limit";
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(EqualsValueClauseSyntax),
            typeof(VariableDeclaratorSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            Trivia = TriviaKind.BlockComment,
            MaxLineLength = 44
        )
    ]
    public Task Fix_overwidth_value_moves_below_equals_with_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                class C
                {
                    public int longFieldName ↓= /* note */ 1234567890↑;
                }
                """,
                """
                class C
                {
                    public int longFieldName = /* note */
                        1234567890;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(EqualsValueClauseSyntax),
            typeof(VariableDeclaratorSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            Trivia = TriviaKind.BlockComment,
            MaxLineLength = 40
        )
    ]
    public Task Fix_moved_header_places_value_after_equals_comment_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓public int longFieldName = /* note */ 1234567890;↑
                }
                """,
                """
                class C
                {
                    public
                        int longFieldName = /* note */
                            1234567890;
                }
                """
            );
}

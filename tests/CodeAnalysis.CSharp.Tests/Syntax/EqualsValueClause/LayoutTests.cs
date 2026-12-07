using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.EqualsValueClause;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(EqualsValueClauseSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment
        )
    ]
    public Task No_diagnostic_for_inline_and_authored_equals_choices_with_protected_gaps() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int Inline =/* value */  0;

                int Trailing =
                    0;

                int Leading
                    = 0;

                int LeadingSeparated // name
                    = // equals
                        0;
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
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_for_multiline_value_below_trailing_or_beside_leading_equals() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                string Trailing =
                    @"first
            exact second line";

                string Leading
                    = @"first
            exact second line";
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EqualsValueClauseSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_trailing_equals_moves_multiline_value_below_without_shifting_its_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string Text ↓= @"first
            exact second line"↑;
            }
            """,
            """
            class C
            {
                string Text =
                    @"first
            exact second line";
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EqualsValueClauseSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_trailing_equals_removes_value_gaps_without_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int Value ↓=


              0↑;
            }
            """,
            """
            class C
            {
                int Value =
                    0;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EqualsValueClauseSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_lone_equals_after_protected_name_joins_value() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int Value // keep
                    ↓=

              0↑;
            }
            """,
            """
            class C
            {
                int Value // keep
                    = 0;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EqualsValueClauseSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_trailing_comment_stays_after_equals_and_value_is_reindented() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int Value ↓= // reason
            0↑;
            }
            """,
            """
            class C
            {
                int Value = // reason
                    0;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EqualsValueClauseSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_missing_whitespace_at_equals_and_value() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int x ↓=0↑;
            }
            """,
            """
            class C
            {
                int x = 0;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EqualsValueClauseSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_at_equals_and_value() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int x ↓= 	0↑;
            }
            """,
            """
            class C
            {
                int x = 0;
            }
            """
        );
}

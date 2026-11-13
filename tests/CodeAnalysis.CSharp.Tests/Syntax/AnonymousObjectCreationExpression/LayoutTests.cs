using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AnonymousObjectCreationExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(AnonymousObjectCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_compact_inline_spaced_inferred_and_canonical_multiline_bodies() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    object single = new { First = 1 };
                    object empty = new { };
                    object spaced = new {  First = 1 , Second = 2  };
                    object inferred = new { value };

                    object multiline =
                        new
                        {
                            First = 1,
                            Second = 2,
                        };
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AnonymousObjectCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_multiline_body_chops_joins_commas_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object value =
                    ↓new {
                        First = 1
                        , Second = 2

                    }↑;
            }
            """,
            """
            class C
            {
                object value =
                    new
                    {
                        First = 1,
                        Second = 2
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AnonymousObjectCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_separated_compact_body_chops_at_creation_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object value =
                    ↓new
                    { First = 1, Second = 2 }↑;
            }
            """,
            """
            class C
            {
                object value =
                    new
                    {
                        First = 1,
                        Second = 2
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AnonymousObjectCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_protected_opener_stays_separated_at_creation_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object value =
                    ↓new // keep
                        {
                            First = 1
                        }↑;
            }
            """,
            """
            class C
            {
                object value =
                    new // keep
                    {
                        First = 1
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AnonymousObjectCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty
    )]
    public Task Fix_multiline_empty_body_moves_opener_and_keeps_multiline_shape() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object value =
                    ↓new {
                    }↑;
            }
            """,
            """
            class C
            {
                object value =
                    new
                    {
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AnonymousObjectCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment,
        ExplicitUniqueAttribute = "Trailing comma and closer comment"
    )]
    public Task Fix_trailing_comma_is_kept_and_closer_comment_uses_member_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object value =
                    ↓new
                    {
                        First = 1,
                    // last
                    }↑;
            }
            """,
            """
            class C
            {
                object value =
                    new
                    {
                        First = 1,
                        // last
                    };
            }
            """
        );
}

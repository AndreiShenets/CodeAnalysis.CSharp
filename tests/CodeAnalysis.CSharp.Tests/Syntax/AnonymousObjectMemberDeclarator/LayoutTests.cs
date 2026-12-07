using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AnonymousObjectMemberDeclarator;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(AnonymousObjectMemberDeclaratorSyntax),
            typeof(AnonymousObjectCreationExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_for_inline_and_authored_equals_choices_and_inferred_members() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                object item =
                    new
                    {
                        Inline = 1,
                        Separated =
                            2,
                        Leading
                            = 3,
                        Below =
                            @"first
            exact second line",
                        Beside
                            = @"first
            exact second line",
                        string.Empty
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AnonymousObjectMemberDeclaratorSyntax),
            typeof(AnonymousObjectCreationExpressionSyntax),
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
                object item =
                    new
                    {
                        ↓Value =


                  1↑
                    };
            }
            """,
            """
            class C
            {
                object item =
                    new
                    {
                        Value =
                            1
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AnonymousObjectMemberDeclaratorSyntax),
            typeof(AnonymousObjectCreationExpressionSyntax),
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
                object item =
                    new
                    {
                        ↓Value // keep
                            =

                  1↑
                    };
            }
            """,
            """
            class C
            {
                object item =
                    new
                    {
                        Value // keep
                            = 1
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AnonymousObjectMemberDeclaratorSyntax),
            typeof(AnonymousObjectCreationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_comment_after_trailing_or_leading_equals_stays_and_value_uses_its_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object item =
                    new
                    {
                        ↓First = // reason
                1↑,
                        ↓Second // keep
                            = // reason
                2↑
                    };
            }
            """,
            """
            class C
            {
                object item =
                    new
                    {
                        First = // reason
                            1,
                        Second // keep
                            = // reason
                                2
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AnonymousObjectMemberDeclaratorSyntax),
            typeof(AnonymousObjectCreationExpressionSyntax),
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
                object item =
                    new
                    {
                        ↓Text = @"first
            exact second line"↑,
                        Other = 2
                    };
            }
            """,
            """
            class C
            {
                object item =
                    new
                    {
                        Text =
                            @"first
            exact second line",
                        Other = 2
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AnonymousObjectMemberDeclaratorSyntax),
            typeof(AnonymousObjectCreationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_after_member_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object item = new { ↓Value =1↑ };
            }
            """,
            """
            class C
            {
                object item = new { Value = 1 };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AnonymousObjectMemberDeclaratorSyntax),
            typeof(AnonymousObjectCreationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_after_member_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object item = new { ↓Value =	 1↑ };
            }
            """,
            """
            class C
            {
                object item = new { Value = 1 };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AnonymousObjectMemberDeclaratorSyntax),
            typeof(AnonymousObjectCreationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_value_break_keeps_member_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void Use(object x) { }

                void M()
                {
                    var v = new { A = ↓-
                        1↑ };

                    Use(v);
                }
            }
            """,
            """
            class C
            {
                void Use(object x) { }

                void M()
                {
                    var v = new { A = -1 };

                    Use(v);
                }
            }
            """
        );
}

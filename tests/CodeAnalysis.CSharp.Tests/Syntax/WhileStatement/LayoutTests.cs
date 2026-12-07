using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.WhileStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(WhileStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_chopped_bodies_and_separated_parentheses() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    while (a)
                        continue;

                    while (a)
                    { }

                    while (a)
                    {
                        M(a, b);
                    }

                    while (a)
                        ;

                    while (
                        a && b
                    )
                        continue;

                    while (
                        a
                        && b
                    )
                    {
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WhileStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_single_line_while_always_chops_embedded_statement_and_braced_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓while (a) continue;↑

                    ↓while (a) { }↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    while (a)
                        continue;

                    while (a)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WhileStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_attached_braces_move_below_header_at_while_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓while (a) {
                        M(a, b);
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    while (a)
                    {
                        M(a, b);
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WhileStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_body_starts_remove_gaps_and_use_while_relative_baselines_around_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓while (a)


                        // Body.

                        {
                        M(a, b);
                    }↑

                    ↓while (a)

                    continue;↑

                    ↓while (a) // Guard.
                            M(a, b);↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    while (a)
                    // Body.
                    {
                        M(a, b);
                    }

                    while (a)
                        continue;

                    while (a) // Guard.
                        M(a, b);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WhileStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_whitespace_only_keyword_paren_break_joins_but_comment_indents_guarded_paren_one_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓while
                        (a)
                        continue;↑

                    ↓while // keep
                    (a)
                        continue;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    while (a)
                        continue;

                    while // keep
                        (a)
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WhileStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_open_paren_with_multiline_condition_separates_condition_and_close_paren() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓while // keep
                        (a
                            && b)
                        continue;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    while // keep
                        (
                            a
                            && b
                        )
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WhileStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_authored_parenthesis_breaks_use_condition_and_while_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓while (
                            a && b
                                )
                        continue;↑

                    ↓while (a && b
                    )
                        continue;↑

                    ↓while (
                        a && b)
                        continue;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    while (
                        a && b
                    )
                        continue;

                    while (
                        a && b
                    )
                        continue;

                    while (
                        a && b
                    )
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WhileStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_multiline_condition_starts_after_open_paren_and_closes_at_while_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓while (a
                        && b)
                        continue;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    while (
                        a
                        && b
                    )
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WhileStatementSyntax),
            typeof(EmptyStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_empty_statement_body_chops_to_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓while (a) ;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    while (a)
                        ;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WhileStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_before_condition_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool condition)
                {
                    ↓while(condition)
                        ;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool condition)
                {
                    while (condition)
                        ;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WhileStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_at_keyword_and_condition_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool condition)
                {
                    ↓while  ( condition	)
                        ;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool condition)
                {
                    while (condition)
                        ;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(WhileStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_condition_break_keeps_parentheses_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool done;

                void M()
                {
                    while (↓!
                        done↑)
                    { }
                }
            }
            """,
            """
            class C
            {
                bool done;

                void M()
                {
                    while (!done)
                    { }
                }
            }
            """
        );
}

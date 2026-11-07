using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.WhileStatement;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(WhileStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_chopped_bodies_inline_spacing_separated_parentheses_and_attached_empty_body() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    while(a)
                        continue;

                    while  (a)
                    { }

                    while (a)
                    {
                        M(a, b);
                    }

                    while (a) ;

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
    [TestArea(
        typeof(WhileStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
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
    [TestArea(
        typeof(WhileStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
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
    [TestArea(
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
    )]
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
    [TestArea(
        typeof(WhileStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_whitespace_only_keyword_paren_break_joins_but_comment_keeps_paren_at_while_baseline() =>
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
    [TestArea(
        typeof(WhileStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment
    )]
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
    [TestArea(
        typeof(WhileStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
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
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(WhileStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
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
    [TestArea(
        typeof(WhileStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        ExplicitUniqueAttribute = "Close paren follows the open paren break"
    )]
    public Task Fix_close_paren_joins_back_without_open_paren_break_and_separates_with_it() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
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
                    while (a && b)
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
    [TestArea(
        typeof(WhileStatementSyntax),
        typeof(EmptyStatementSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_empty_statement_body_joins_header_but_comment_keeps_it_at_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓while (a)

                        ;↑

                    ↓while (a) // Wait.
                    ;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    while (a);

                    while (a) // Wait.
                        ;
                }
            }
            """
        );
}

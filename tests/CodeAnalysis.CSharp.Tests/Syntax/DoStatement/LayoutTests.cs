using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.DoStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(DoStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_chopped_bodies_separate_while_and_separated_parentheses() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    do
                        continue;
                    while (a);

                    do
                    { }
                    while (a);

                    do
                    {
                        M(a, b);
                    }
                    while (a);

                    do
                        ;
                    while (a);

                    do
                        continue;
                    while (
                        a && b
                    );

                    do
                    {
                    }
                    while (
                        a
                        && b
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(DoStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_single_line_do_always_chops_body_and_starts_while_on_its_own_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓do continue; while (a);↑

                    ↓do { } while (a);↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    do
                        continue;
                    while (a);

                    do
                    { }
                    while (a);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(DoStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_attached_braces_move_below_do_and_while_starts_its_own_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓do {
                        M(a, b);
                    } while (a);↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    do
                    {
                        M(a, b);
                    }
                    while (a);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(DoStatementSyntax),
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
    public Task Fix_body_and_while_starts_remove_gaps_and_use_do_relative_baselines_around_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓do


                        // Body.

                        {
                        M(a, b);
                    }


                        // Loop.

                        while (a);↑

                    ↓do

                    continue;

                    while (a);↑

                    ↓do // Guard.
                            M(a, b);
                        while (a);↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    do
                    // Body.
                    {
                        M(a, b);
                    }
                    // Loop.
                    while (a);

                    do
                        continue;
                    while (a);

                    do // Guard.
                        M(a, b);
                    while (a);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(DoStatementSyntax),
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
    public Task Fix_whitespace_only_while_paren_break_joins_but_comment_indents_guarded_paren_one_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓do
                        continue;
                    while
                        (a);↑

                    ↓do
                        continue;
                    while // keep
                    (a);↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    do
                        continue;
                    while (a);

                    do
                        continue;
                    while // keep
                        (a);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(DoStatementSyntax),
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
                    ↓do
                        continue;
                    while // keep
                        (a
                            && b);↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    do
                        continue;
                    while // keep
                        (
                            a
                            && b
                        );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(DoStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_authored_parenthesis_breaks_use_condition_and_do_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓do
                        continue;
                    while (
                            a && b
                                );↑

                    ↓do
                        continue;
                    while (a && b
                    );↑

                    ↓do
                        continue;
                    while (
                        a && b);↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    do
                        continue;
                    while (
                        a && b
                    );

                    do
                        continue;
                    while (
                        a && b
                    );

                    do
                        continue;
                    while (
                        a && b
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(DoStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_multiline_condition_starts_after_open_paren_and_closes_at_do_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓do
                        continue;
                    while (a
                        && b);↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    do
                        continue;
                    while (
                        a
                        && b
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(DoStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment,
            ExplicitUniqueAttribute = "Semicolon follows the close paren"
        )
    ]
    public Task Fix_whitespace_only_semicolon_break_joins_but_comment_keeps_semicolon_at_do_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓do
                        continue;
                    while (a)
                            ;↑

                    ↓do
                        continue;
                    while (a) // keep
                            ;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    do
                        continue;
                    while (a);

                    do
                        continue;
                    while (a) // keep
                    ;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(DoStatementSyntax),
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
                    ↓do; while (a);↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    do
                        ;
                    while (a);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(DoStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_missing_whitespace_at_while_header_and_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool b)
                {
                    ↓do
                        ;
                    while(b);↑
                }
            }
            """,
            """
            class C
            {
                void M(bool b)
                {
                    do
                        ;
                    while (b);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(DoStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_at_while_header_and_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool b)
                {
                    ↓do
                        ;
                    while 	(  b  )  ;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool b)
                {
                    do
                        ;
                    while (b);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(DoStatementSyntax),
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
                    do
                    { }
                    while (↓!
                        done↑);
                }
            }
            """,
            """
            class C
            {
                bool done;

                void M()
                {
                    do
                    { }
                    while (!done);
                }
            }
            """
        );
}

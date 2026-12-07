using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.LockStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(LockStatementSyntax),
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
                void M(object a)
                {
                    lock (a)
                        M(a);

                    lock (a)
                    { }

                    lock (a)
                    {
                        M(a);
                    }

                    lock (a)
                        ;

                    lock (
                        a
                    )
                        M(a);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LockStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_single_line_lock_always_chops_embedded_empty_and_braced_bodies() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(object a)
                {
                    ↓lock (a) M(a);↑

                    ↓lock (a) ;↑

                    ↓lock (a) { }↑
                }
            }
            """,
            """
            class C
            {
                void M(object a)
                {
                    lock (a)
                        M(a);

                    lock (a)
                        ;

                    lock (a)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LockStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_attached_braces_move_below_header_at_lock_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(object a)
                {
                    ↓lock (a) {
                        M(a);
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(object a)
                {
                    lock (a)
                    {
                        M(a);
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LockStatementSyntax),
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
    public Task Fix_body_starts_remove_gaps_and_use_lock_relative_baselines_around_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(object a)
                {
                    ↓lock (a)


                        // Body.

                        {
                        M(a);
                    }↑

                    ↓lock (a)

                    M(a);↑

                    ↓lock (a) // Guard.
                            M(a);↑
                }
            }
            """,
            """
            class C
            {
                void M(object a)
                {
                    lock (a)
                    // Body.
                    {
                        M(a);
                    }

                    lock (a)
                        M(a);

                    lock (a) // Guard.
                        M(a);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LockStatementSyntax),
            typeof(LockStatementSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_stacked_lock_bodies_at_outer_baseline_and_other_statements_one_level_in() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(object a, object b, System.IDisposable d)
                {
                    lock (a)
                    lock (b)
                    {
                        M(a, b, d);
                    }

                    lock (a)
                    lock (b)
                    lock (a)
                        M(a, b, d);

                    lock (a)
                        using (d)
                            M(a, b, d);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LockStatementSyntax),
            typeof(LockStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_stacked_lock_body_starts_at_outer_baseline_without_gaps_after_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(object a, object b)
                {
                    ↓lock (a) lock (b)
                    {
                        M(a, b);
                    }↑

                    ↓lock (a)

                        // Inner.
                        lock (b)
                            M(a, b);↑
                }
            }
            """,
            """
            class C
            {
                void M(object a, object b)
                {
                    lock (a)
                    lock (b)
                    {
                        M(a, b);
                    }

                    lock (a)
                    // Inner.
                    lock (b)
                        M(a, b);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LockStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_keyword_paren_break_joins_but_comment_indents_guarded_paren_one_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(object a)
                {
                    ↓lock

            (a)
                        M(a);↑

                    ↓lock // keep
                    (a)
                        M(a);↑
                }
            }
            """,
            """
            class C
            {
                void M(object a)
                {
                    lock (a)
                        M(a);

                    lock // keep
                        (a)
                        M(a);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LockStatementSyntax),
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
    public Task Fix_guarded_open_paren_with_multiline_expression_separates_expression_and_close_paren() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(object a, object b)
                {
                    ↓lock // keep
                        (a
                            ?? b)
                        M(a, b);↑
                }
            }
            """,
            """
            class C
            {
                void M(object a, object b)
                {
                    lock // keep
                        (
                            a
                            ?? b
                        )
                        M(a, b);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LockStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_authored_parenthesis_breaks_use_expression_and_lock_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(object a)
                {
                    ↓lock (
                            a
                                )
                        M(a);↑

                    ↓lock (a
                    )
                        M(a);↑

                    ↓lock (
                        a)
                        M(a);↑
                }
            }
            """,
            """
            class C
            {
                void M(object a)
                {
                    lock (
                        a
                    )
                        M(a);

                    lock (
                        a
                    )
                        M(a);

                    lock (
                        a
                    )
                        M(a);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LockStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_multiline_expression_starts_after_open_paren_and_closes_at_lock_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(object a, object b)
                {
                    ↓lock (a
                        ?? b)
                        M(a, b);↑
                }
            }
            """,
            """
            class C
            {
                void M(object a, object b)
                {
                    lock (
                        a
                        ?? b
                    )
                        M(a, b);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LockStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_missing_whitespace_at_keyword_and_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    object gate = new();

                    ↓lock(gate)
                    { }↑
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    object gate = new();

                    lock (gate)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LockStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_at_keyword_and_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    object gate = new();

                    ↓lock  ( gate	)
                    { }↑
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    object gate = new();

                    lock (gate)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LockStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_expression_break_keeps_parentheses_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object o = new();

                void M()
                {
                    lock (↓o.
                        ToString↑())
                    { }
                }
            }
            """,
            """
            class C
            {
                object o = new();

                void M()
                {
                    lock (o.ToString())
                    { }
                }
            }
            """
        );
}

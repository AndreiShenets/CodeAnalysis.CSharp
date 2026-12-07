using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SwitchStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task No_diagnostic_for_chopped_bodies_and_preserved_section_grouping() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    { }

                    switch (value)
                    {
                    }

                    switch (value)
                    {
                        case 1:
                            break;

                        case 2:
                            break;

                        case 3:
                        case 4:
                            return;


                        default:
                            return;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_sections_sharing_brace_lines_start_own_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    ↓switch (value) { case 1:
                            break;

                        default:
                            return; }↑
                }
            }
            """,
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        case 1:
                            break;

                        default:
                            return;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_header_line_opener_and_misplaced_sections_use_structural_baselines_without_brace_edge_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    ↓switch (value) {

              case 1:
                            break;
                            default:
                            break;

                }↑
                }
            }
            """,
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        case 1:
                            break;

                        default:
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.NoBlankLines
        )
    ]
    public Task Fix_adjacent_multiline_sections_require_blank_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    ↓switch (value)
                    {
                        case 1:
                            break;
                        case 2:
                            break;
                        case 3:
                        case 4:
                            break;
                        default:
                            return;
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        case 1:
                            break;

                        case 2:
                            break;

                        case 3:
                        case 4:
                            break;

                        default:
                            return;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_authored_paren_breaks_place_expression_one_level_in_and_closer_at_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    ↓switch (
            value
                            )
                    {
                        default:
                            break;
                    }↑

                    ↓switch (value
                    )
                    {
                        default:
                            break;
                    }↑

                    ↓switch (
                        value)
                    {
                        default:
                            break;
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(int value)
                {
                    switch (
                        value
                    )
                    {
                        default:
                            break;
                    }

                    switch (
                        value
                    )
                    {
                        default:
                            break;
                    }

                    switch (
                        value
                    )
                    {
                        default:
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.SingleBlankLine,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_whitespace_only_keyword_paren_break_joins_while_comment_indents_guarded_opener_one_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    ↓switch

            (value) { default:
                            break; }↑

                    ↓switch // Keep.
                    (value)
                    {
                        default:
                            break;
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                        default:
                            break;
                    }

                    switch // Keep.
                        (value)
                    {
                        default:
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.NoBlankLines
        )
    ]
    public Task Fix_tuple_governing_expression_without_owned_parens_joins_keyword() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    ↓switch
            (value, value) { default:
                            break; }↑
                }
            }
            """,
            """
            class C
            {
                void M(int value)
                {
                    switch (value, value)
                    {
                        default:
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            ExplicitUniqueAttribute = "Multiline tuple governing expression without switch-owned parens"
        )
    ]
    public Task Fix_multiline_tuple_governing_expression_moves_intact_to_continuation_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    ↓switch (value,
                            value)
                    {
                        default:
                            break;
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(int value)
                {
                    switch
                        (
                            value,
                            value
                        )
                    {
                        default:
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_multiline_condition_starts_after_opener_and_puts_closer_at_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool first, bool second)
                {
                    ↓switch (first
                        && second)
                    {
                        default:
                            break;
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(bool first, bool second)
                {
                    switch (
                        first
                        && second
                    )
                    {
                        default:
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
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
    public Task Fix_guarded_opener_with_multiline_condition_separates_condition_and_closer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool first, bool second)
                {
                    ↓switch // Keep.
                        (first
                            && second)
                    {
                        default:
                            break;
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(bool first, bool second)
                {
                    switch // Keep.
                        (
                            first
                            && second
                        )
                    {
                        default:
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment
        )
    ]
    public Task Fix_standalone_comments_use_section_baseline_and_opener_comment_stays_attached() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    ↓switch (value)
                    { // Dispatch.
            // First.
                            case 1:
                            break;
                /* Rest. */
                        default:
                            break;
            // End.
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    { // Dispatch.
                        // First.
                        case 1:
                            break;

                        /* Rest. */
                        default:
                            break;
                        // End.
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_fitting_compact_empty_body_always_moves_intact_below_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    ↓switch (value) { }↑
                }
            }
            """,
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_multiline_empty_body_moves_opener_below_header_and_removes_gap_without_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    ↓switch (value) {

                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    {
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_excess_whitespace_at_keyword_parentheses_and_empty_braces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    ↓switch 	(  value  )
                    {  }↑

                    ↓switch 	(value, value)
                    { }↑
                }
            }
            """,
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    { }

                    switch (value, value)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_missing_whitespace_at_keyword_parentheses_and_empty_braces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value)
                {
                    ↓switch(value)
                    {}↑

                    ↓switch(value, value)
                    { }↑
                }
            }
            """,
            """
            class C
            {
                void M(int value)
                {
                    switch (value)
                    { }

                    switch (value, value)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_guarded_tuple_expression_one_level_in() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int a, int b)
                {
                    switch // keep
                        (a, b)
                    {
                        default:
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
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
                bool done;

                void M()
                {
                    switch (↓!
                        done↑)
                    {
                        default:
                            break;
                    }
                }
            }
            """,
            """
            class C
            {
                bool done;

                void M()
                {
                    switch (!done)
                    {
                        default:
                            break;
                    }
                }
            }
            """
        );
}
